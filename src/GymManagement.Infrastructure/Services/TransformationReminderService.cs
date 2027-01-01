using GymManagement.Core.Assessments;
using GymManagement.Core.Notifications;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GymManagement.Infrastructure.Services;

public sealed class TransformationReminderService : ITransformationReminderService
{
    private readonly ApplicationDbContext _db;
    private readonly INotificationEventService _events;
    private readonly IMemberPushNotificationService _push;
    private readonly ILogger<TransformationReminderService> _logger;

    public TransformationReminderService(
        ApplicationDbContext db,
        INotificationEventService events,
        IMemberPushNotificationService push,
        ILogger<TransformationReminderService> logger)
    {
        _db = db;
        _events = events;
        _push = push;
        _logger = logger;
    }

    public async Task<int> CreateDueRemindersAsync(CancellationToken cancellationToken = default)
    {
        var members = await _db.Members.AsNoTracking()
            .Where(m => !m.IsDeleted)
            .Select(m => m.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (members.Count == 0)
            return 0;

        var users = await _db.Users.AsNoTracking()
            .Where(u => members.Contains(u.Id) && u.IsActive && !u.IsDeleted)
            .Select(u => new
            {
                u.Id,
                Name = ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim(),
                u.PreferredUtcOffsetMinutes,
            })
            .ToListAsync(cancellationToken);

        var cycles = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => members.Contains(c.UserId) && c.IsCurrent)
            .ToListAsync(cancellationToken);
        var planIds = cycles.Select(c => c.WorkoutPlanId).Distinct().ToList();
        var plans = await _db.WorkoutPlans.AsNoTracking()
            .Where(p => planIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => new { p.Name, p.DurationDays }, cancellationToken);
        var checkpoints = await _db.MemberWorkoutCheckpoints.AsNoTracking()
            .Where(c => members.Contains(c.UserId))
            .ToListAsync(cancellationToken);
        var assessments = await _db.TrainerMemberAssessments.AsNoTracking()
            .Where(a => members.Contains(a.UserId))
            .OrderByDescending(a => a.AssessmentDate)
            .ToListAsync(cancellationToken);
        var existingKeys = await _db.TransformationReminderLogs.AsNoTracking()
            .Select(r => r.DedupKey)
            .ToListAsync(cancellationToken);
        var seen = existingKeys.ToHashSet(StringComparer.Ordinal);

        var created = 0;
        foreach (var user in users)
        {
            var offset = TransformationReminderRules.ResolveOffset(user.PreferredUtcOffsetMinutes);
            var localToday = TransformationReminderRules.LocalDate(DateTime.UtcNow, offset);
            var cycle = cycles.Where(c => c.UserId == user.Id).OrderByDescending(c => c.CycleNumber).FirstOrDefault();
            plans.TryGetValue(cycle?.WorkoutPlanId ?? 0, out var plan);
            var memberCheckpoints = checkpoints.Where(c => c.UserId == user.Id).ToList();
            var latestAssessment = assessments.FirstOrDefault(a => a.UserId == user.Id);

            if (cycle != null && latestAssessment == null)
            {
                created += await TryCreateAsync(user.Id, user.Name, plan?.Name, TransformationReminderRules.InitialAssessment, NotificationTemplateCodes.InitialAssessmentReminder, $"cycle:{cycle.Id}", localToday, offset, cycle.AnchorDate, seen, cancellationToken);
            }

            foreach (var checkpoint in memberCheckpoints)
            {
                var status = MemberWorkoutCheckpointRules.ResolveStatus(checkpoint.Status, checkpoint.ScheduledDate, localToday, checkpoint.RecordedDate);
                if (status == MemberWorkoutCheckpointRules.Pending
                    && checkpoint.ScheduledDate.Date >= localToday
                    && checkpoint.ScheduledDate.Date <= localToday.AddDays(TransformationReminderRules.UpcomingWindowDays))
                {
                    created += await TryCreateAsync(user.Id, user.Name, plan?.Name, TransformationReminderRules.UpcomingCheckpoint, NotificationTemplateCodes.UpcomingCheckpointReminder, $"checkpoint:{checkpoint.Id}", localToday, offset, checkpoint.ScheduledDate, seen, cancellationToken);
                }
                if (status == MemberWorkoutCheckpointRules.Overdue)
                {
                    created += await TryCreateAsync(user.Id, user.Name, plan?.Name, TransformationReminderRules.OverdueCheckpoint, NotificationTemplateCodes.OverdueCheckpointReminder, $"checkpoint:{checkpoint.Id}", localToday, offset, checkpoint.ScheduledDate, seen, cancellationToken);
                }
            }

            if (latestAssessment?.NextAssessmentDate is DateTime next && next.Date <= localToday)
            {
                created += await TryCreateAsync(user.Id, user.Name, plan?.Name, TransformationReminderRules.TrainerReview, NotificationTemplateCodes.TrainerReviewReminder, $"assessment:{latestAssessment.Id}", localToday, offset, next, seen, cancellationToken);
            }

            if (cycle != null && plan != null && plan.DurationDays > 0)
            {
                var end = cycle.AnchorDate.Date.AddDays(plan.DurationDays - 1);
                if (localToday >= end)
                {
                    created += await TryCreateAsync(user.Id, user.Name, plan.Name, TransformationReminderRules.ProgramCompletion, NotificationTemplateCodes.ProgramCompletionReminder, $"cycle:{cycle.Id}", localToday, offset, end, seen, cancellationToken);
                }
            }
        }

        if (created > 0)
            await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Transformation reminders: created {Count} delivery record(s).", created);
        return created;
    }

    private async Task<int> TryCreateAsync(
        int userId,
        string memberName,
        string? programName,
        string reminderType,
        string templateCode,
        string subjectKey,
        DateTime localToday,
        int offset,
        DateTime? dueDate,
        HashSet<string> seen,
        CancellationToken ct)
    {
        var key = TransformationReminderRules.DedupKey(reminderType, userId, subjectKey, localToday);
        if (!seen.Add(key))
            return 0;

        var message = TransformationReminderRules.SafeMessage(reminderType, memberName, programName, dueDate);
        if (TransformationReminderRules.ContainsSensitiveContent(message))
            message = TransformationReminderRules.SafeMessage(reminderType, "Member", "your program", dueDate);

        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            Title = "Transformation reminder",
            Message = message,
            NotificationType = "transformation_reminder",
            IsRead = false,
            CreatedDate = DateTime.UtcNow,
        });
        _db.TransformationReminderLogs.Add(new TransformationReminderLog
        {
            UserId = userId,
            ReminderType = reminderType,
            DedupKey = key,
            Channel = "InApp",
            Status = "Sent",
            Message = message,
            LocalDate = localToday,
            UtcOffsetMinutes = offset,
            CreatedDate = DateTime.UtcNow,
        });

        await _push.SendToUserAsync(userId, "Transformation reminder", message, "transformation_reminder", ct);
        await _events.QueueTransformationReminderAsync(
            userId,
            templateCode,
            new Dictionary<string, string?>
            {
                ["MemberName"] = string.IsNullOrWhiteSpace(memberName) ? "Member" : memberName,
                ["ProgramName"] = string.IsNullOrWhiteSpace(programName) ? "your program" : programName,
                ["DueDate"] = dueDate?.ToString("dd MMM yyyy") ?? "",
                ["ReminderMessage"] = message,
            },
            ct);

        return 1;
    }
}
