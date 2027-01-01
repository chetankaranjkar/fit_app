using GymManagement.Core.Assessments;
using GymManagement.Core.DTOs;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class TransformationAnalyticsService : ITransformationAnalyticsService
{
    private readonly ApplicationDbContext _db;
    private readonly IBranchScopeService _branchScope;

    public TransformationAnalyticsService(ApplicationDbContext db, IBranchScopeService branchScope)
    {
        _db = db;
        _branchScope = branchScope;
    }

    public async Task<TransformationAnalyticsDto> GetAsync(int utcOffsetMinutes, CancellationToken ct = default)
    {
        var scope = await _branchScope.CurrentAsync(ct);
        var members = await _db.Users.AsNoTracking()
            .Where(u => !u.IsDeleted && u.IsActive)
            .Select(u => new { u.Id, u.HomeBranchId })
            .ToListAsync(ct);
        var memberIds = members
            .Where(u => scope.IsUnrestricted || (u.HomeBranchId != null && scope.BranchIds.Contains(u.HomeBranchId.Value)))
            .Select(u => u.Id)
            .ToList();

        var activePrograms = await _db.UserSchedules.AsNoTracking()
            .Where(s => memberIds.Contains(s.UserId) && s.IsActive && !s.IsDeleted)
            .Select(s => s.UserId)
            .Distinct()
            .CountAsync(ct);

        var localToday = DateTime.UtcNow.AddMinutes(utcOffsetMinutes).Date;
        var checkpoints = await _db.MemberWorkoutCheckpoints.AsNoTracking()
            .Where(c => memberIds.Contains(c.UserId))
            .ToListAsync(ct);
        var completed = checkpoints.Count(c =>
            MemberWorkoutCheckpointRules.ResolveStatus(c.Status, c.ScheduledDate, localToday, c.RecordedDate) == MemberWorkoutCheckpointRules.Completed);
        var scheduled = checkpoints.Count;

        var assessments = await _db.TrainerMemberAssessments.AsNoTracking()
            .Where(a => memberIds.Contains(a.UserId) && a.NextAssessmentDate != null)
            .Select(a => new { a.UserId, a.NextAssessmentDate, a.AssessmentDate })
            .ToListAsync(ct);
        var overdueReviews = assessments
            .GroupBy(a => a.UserId)
            .Count(g => g.OrderByDescending(a => a.AssessmentDate).First().NextAssessmentDate!.Value.Date < localToday);

        var from = localToday.AddDays(-13);
        var workouts = await _db.WorkoutSessions.AsNoTracking()
            .Where(s => s.UserId != null && memberIds.Contains(s.UserId.Value) && s.IsCompleted)
            .Select(s => new { UserId = s.UserId!.Value, Date = (s.WorkoutDate ?? s.SessionDate).Date })
            .ToListAsync(ct);
        var visits = await _db.AttendanceLogs.AsNoTracking()
            .Where(a => a.UserId != null && memberIds.Contains(a.UserId.Value) && a.AttendanceDate >= from)
            .Select(a => new { UserId = a.UserId!.Value, Date = a.AttendanceDate.Date })
            .ToListAsync(ct);

        var trend = Enumerable.Range(0, 14)
            .Select(offset =>
            {
                var day = from.AddDays(offset);
                return new TransformationEngagementPointDto
                {
                    Date = day.ToString("yyyy-MM-dd"),
                    CompletedWorkouts = workouts.Count(w => w.Date == day),
                    CheckIns = visits.Count(v => v.Date == day),
                };
            })
            .ToList();

        return new TransformationAnalyticsDto
        {
            ActiveTransformationPrograms = activePrograms,
            ScheduledCheckpoints = scheduled,
            CompletedCheckpoints = completed,
            AssessmentCompletionRatePercent = TransformationAnalyticsRules.Rate(completed, scheduled),
            OverdueTrainerReviews = overdueReviews,
            MembersWithRecentWorkout = workouts.Where(w => w.Date >= localToday.AddDays(-7)).Select(w => w.UserId).Distinct().Count(),
            MembersWithRecentCheckIn = visits.Where(v => v.Date >= localToday.AddDays(-7)).Select(v => v.UserId).Distinct().Count(),
            EngagementTrend = trend,
        };
    }
}
