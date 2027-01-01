using GymManagement.Core.Assessments;
using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class TrainerMemberAssessmentService : ITrainerMemberAssessmentService
{
    private readonly ApplicationDbContext _db;
    private readonly IUserInstructorService _instructors;
    private readonly IMemberSensitiveAccessService _access;

    public TrainerMemberAssessmentService(
        ApplicationDbContext db,
        IUserInstructorService instructors,
        IMemberSensitiveAccessService access)
    {
        _db = db;
        _instructors = instructors;
        _access = access;
    }

    public async Task<TrainerAssessmentQueueDto> GetQueueForTrainerAsync(int trainerProfileId, int utcOffsetMinutes, CancellationToken ct = default)
    {
        var assigned = await _instructors.GetTrainerAssignedClientsAsync(trainerProfileId);
        var userIds = assigned.Select(c => c.UserId).Distinct().ToList();
        if (userIds.Count == 0)
            return new TrainerAssessmentQueueDto();

        var localToday = DateTime.UtcNow.AddMinutes(utcOffsetMinutes).Date;
        var users = await _db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id) && u.IsActive && !u.IsDeleted)
            .Select(u => new { u.Id, Name = ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim() })
            .ToListAsync(ct);

        var assessments = await _db.TrainerMemberAssessments.AsNoTracking()
            .Where(a => userIds.Contains(a.UserId))
            .OrderByDescending(a => a.AssessmentDate)
            .ThenByDescending(a => a.Id)
            .ToListAsync(ct);
        var latestAssessment = assessments
            .GroupBy(a => a.UserId)
            .ToDictionary(g => g.Key, g => g.First());

        var measurements = await _db.BodyMetricsLogs.AsNoTracking()
            .Where(m => userIds.Contains(m.UserId))
            .OrderByDescending(m => m.MeasurementDate)
            .ThenByDescending(m => m.Id)
            .Select(m => new { m.UserId, m.MeasurementDate, m.WeightKg })
            .ToListAsync(ct);
        var latestMeasurement = measurements.GroupBy(m => m.UserId).ToDictionary(g => g.Key, g => g.First());

        var workouts = await _db.WorkoutSessions.AsNoTracking()
            .Where(s => s.UserId != null && userIds.Contains(s.UserId.Value) && s.IsCompleted)
            .OrderByDescending(s => s.WorkoutDate ?? s.SessionDate)
            .Select(s => new { UserId = s.UserId!.Value, WorkoutDate = s.WorkoutDate ?? s.SessionDate })
            .ToListAsync(ct);
        var latestWorkout = workouts.GroupBy(s => s.UserId).ToDictionary(g => g.Key, g => g.First());

        var checkpoints = await _db.MemberWorkoutCheckpoints.AsNoTracking()
            .Where(c => userIds.Contains(c.UserId))
            .OrderByDescending(c => c.ScheduledDate)
            .ThenByDescending(c => c.DayNumber)
            .ToListAsync(ct);
        var latestCheckpoint = checkpoints.GroupBy(c => c.UserId).ToDictionary(g => g.Key, g => g.First());

        var requiring = new List<TrainerAssessmentQueueItemDto>();
        var upcoming = new List<TrainerAssessmentQueueItemDto>();
        var overdue = new List<TrainerAssessmentQueueItemDto>();

        foreach (var user in users)
        {
            latestAssessment.TryGetValue(user.Id, out var assessment);
            latestMeasurement.TryGetValue(user.Id, out var measurement);
            latestWorkout.TryGetValue(user.Id, out var workout);
            latestCheckpoint.TryGetValue(user.Id, out var checkpoint);
            var status = checkpoint == null
                ? null
                : MemberWorkoutCheckpointRules.ResolveStatus(checkpoint.Status, checkpoint.ScheduledDate, localToday, checkpoint.RecordedDate);
            var queue = TrainerAssessmentRules.Classify(
                localToday,
                assessment?.NextAssessmentDate,
                checkpoint?.ScheduledDate,
                status,
                assessment != null);
            var item = new TrainerAssessmentQueueItemDto
            {
                UserId = user.Id,
                MemberName = string.IsNullOrWhiteSpace(user.Name) ? $"Member {user.Id}" : user.Name,
                QueueStatus = queue,
                LastMeasurementDate = measurement?.MeasurementDate.ToString("yyyy-MM-dd"),
                LastRecordedWeightKg = measurement?.WeightKg,
                LastWorkoutDate = workout?.WorkoutDate.ToString("yyyy-MM-dd"),
                LatestCheckpointLabel = checkpoint == null ? null : MemberWorkoutCheckpointRules.Label(checkpoint.DayNumber),
                LatestCheckpointStatus = status,
                NextAssessmentDate = assessment?.NextAssessmentDate?.ToString("yyyy-MM-dd"),
            };
            if (queue == TrainerAssessmentRules.Overdue) overdue.Add(item);
            else if (queue == TrainerAssessmentRules.Upcoming) upcoming.Add(item);
            else if (queue == TrainerAssessmentRules.RequiresAssessment) requiring.Add(item);
        }

        return new TrainerAssessmentQueueDto
        {
            RequiringAssessment = requiring,
            Upcoming = upcoming,
            Overdue = overdue,
        };
    }

    public async Task<IReadOnlyList<TrainerMemberAssessmentDto>> ListForMemberAsync(int userId, CancellationToken ct = default)
    {
        await _access.EnsureCanAccessMemberAsync(userId, ct);
        var rows = await _db.TrainerMemberAssessments.AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.AssessmentDate)
            .ThenByDescending(a => a.Id)
            .ToListAsync(ct);
        var trainerIds = rows.Select(r => r.TrainerUserId).Distinct().ToList();
        var names = await _db.Users.AsNoTracking()
            .Where(u => trainerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim(), ct);
        return rows.Select(row => Map(row, names.GetValueOrDefault(row.TrainerUserId))).ToList();
    }

    public async Task<TrainerMemberAssessmentDto> CreateAsync(int userId, int trainerUserId, SaveTrainerMemberAssessmentDto dto, CancellationToken ct = default)
    {
        await _access.EnsureCanAccessMemberAsync(userId, ct);
        var error = TrainerAssessmentRules.ValidateNotes(
            dto.ProgressObservations,
            dto.TechniqueObservations,
            dto.StrengthEnduranceChanges,
            dto.WorkoutAdherence,
            dto.RecoveryFeedback,
            dto.MemberReportedConcerns,
            dto.NextProgramRecommendations);
        if (error != null)
            throw new InvalidOperationException(error);

        if (dto.MemberWorkoutCycleId is int cycleId)
        {
            var ownsCycle = await _db.MemberWorkoutCycles.AsNoTracking()
                .AnyAsync(c => c.Id == cycleId && c.UserId == userId, ct);
            if (!ownsCycle)
                throw new InvalidOperationException("The selected workout cycle was not found for this member.");
        }

        var row = new TrainerMemberAssessment
        {
            UserId = userId,
            TrainerUserId = trainerUserId,
            MemberWorkoutCycleId = dto.MemberWorkoutCycleId,
            AssessmentDate = (dto.AssessmentDate ?? DateTime.UtcNow).Date,
            ProgressObservations = Trim(dto.ProgressObservations),
            TechniqueObservations = Trim(dto.TechniqueObservations),
            StrengthEnduranceChanges = Trim(dto.StrengthEnduranceChanges),
            WorkoutAdherence = Trim(dto.WorkoutAdherence),
            RecoveryFeedback = Trim(dto.RecoveryFeedback),
            MemberReportedConcerns = Trim(dto.MemberReportedConcerns),
            NextProgramRecommendations = Trim(dto.NextProgramRecommendations),
            NextAssessmentDate = dto.NextAssessmentDate?.Date,
            CreatedDate = DateTime.UtcNow,
        };
        _db.TrainerMemberAssessments.Add(row);
        await _db.SaveChangesAsync(ct);

        var trainerName = await _db.Users.AsNoTracking()
            .Where(u => u.Id == trainerUserId)
            .Select(u => ((u.FirstName ?? "") + " " + (u.LastName ?? "")).Trim())
            .FirstOrDefaultAsync(ct);
        return Map(row, trainerName);
    }

    private static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static TrainerMemberAssessmentDto Map(TrainerMemberAssessment row, string? trainerName) => new()
    {
        Id = row.Id,
        UserId = row.UserId,
        TrainerUserId = row.TrainerUserId,
        TrainerName = string.IsNullOrWhiteSpace(trainerName) ? null : trainerName,
        MemberWorkoutCycleId = row.MemberWorkoutCycleId,
        AssessmentDate = row.AssessmentDate.ToString("yyyy-MM-dd"),
        ProgressObservations = row.ProgressObservations,
        TechniqueObservations = row.TechniqueObservations,
        StrengthEnduranceChanges = row.StrengthEnduranceChanges,
        WorkoutAdherence = row.WorkoutAdherence,
        RecoveryFeedback = row.RecoveryFeedback,
        MemberReportedConcerns = row.MemberReportedConcerns,
        NextProgramRecommendations = row.NextProgramRecommendations,
        NextAssessmentDate = row.NextAssessmentDate?.ToString("yyyy-MM-dd"),
        CreatedAtUtc = row.CreatedDate.ToString("o"),
    };
}
