using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class MemberCycleProgressService : IMemberCycleProgressService
{
    private readonly ApplicationDbContext _db;
    private readonly WorkoutPlanScheduleResolver _scheduleResolver;
    private readonly IMemberWorkoutCheckpointService _checkpoints;

    public MemberCycleProgressService(
        ApplicationDbContext db,
        WorkoutPlanScheduleResolver scheduleResolver,
        IMemberWorkoutCheckpointService checkpoints)
    {
        _db = db;
        _scheduleResolver = scheduleResolver;
        _checkpoints = checkpoints;
    }

    public async Task<MemberCycleProgressReportDto> GetForUserAsync(
        int userId,
        int utcOffsetMinutes,
        int? callerUserId,
        bool callerHasFullUsersAccess,
        CancellationToken ct = default)
    {
        var memberExists = await _db.Members.AsNoTracking()
            .AnyAsync(m => m.UserId == userId && !m.IsDeleted, ct);
        if (!memberExists)
            throw new NotFoundException("Member profile not found for this user.");

        var isSelf = callerUserId.HasValue && callerUserId.Value == userId;
        var assigned = false;
        if (!callerHasFullUsersAccess && !isSelf)
            assigned = await HasActiveCoachAssignmentAsync(callerUserId, userId, ct);
        if (!MemberWorkoutHistoryRules.CanView(isSelf, callerHasFullUsersAccess, assigned))
            throw new UnauthorizedAccessException("Not allowed to view this member's progress.");

        var cycles = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => c.UserId == userId)
            .Select(c => new MemberCycleProgressCycle
            {
                Id = c.Id,
                WorkoutPlanId = c.WorkoutPlanId,
                CycleNumber = c.CycleNumber,
                AnchorDate = c.AnchorDate,
                Reason = c.Reason,
            })
            .ToListAsync(ct);

        var sessions = await _db.WorkoutSessions.AsNoTracking()
            .Where(s => s.UserId == userId && !s.IsDeleted)
            .Select(s => new
            {
                s.Id,
                s.WorkoutPlanId,
                s.MemberWorkoutCycleId,
                s.SessionStartUtc,
                s.SessionDate,
                s.WorkoutDate,
                s.Status,
                s.IsCompleted,
            })
            .ToListAsync(ct);

        var sessionIds = sessions.Select(s => s.Id).ToList();
        var tracked = sessionIds.Count == 0
            ? new List<SetRow>()
            : await _db.WorkoutSessionExercises.AsNoTracking()
                .Where(e => sessionIds.Contains(e.WorkoutSessionId))
                .Select(e => new SetRow
                {
                    SessionId = e.WorkoutSessionId,
                    Legacy = false,
                    ExerciseId = e.ExerciseId,
                    ExerciseName = e.ExerciseName,
                    NameIsSnapshot = true,
                    TargetReps = e.TargetReps,
                    TargetWeight = e.TargetWeight,
                    ActualReps = e.ActualReps,
                    ActualWeight = e.ActualWeight,
                    IsCompleted = e.IsCompleted,
                })
                .ToListAsync(ct);

        var trackedSessionIds = tracked.Select(t => t.SessionId).ToHashSet();
        var legacyIds = sessionIds.Where(id => !trackedSessionIds.Contains(id)).ToList();
        var legacy = legacyIds.Count == 0
            ? new List<SetRow>()
            : await (
                from log in _db.WorkoutLogs.AsNoTracking()
                join exercise in _db.Exercises.AsNoTracking() on log.ExerciseId equals exercise.Id
                where legacyIds.Contains(log.WorkoutSessionId)
                select new SetRow
                {
                    SessionId = log.WorkoutSessionId,
                    Legacy = true,
                    ExerciseId = log.ExerciseId,
                    ExerciseName = exercise.Name,
                    NameIsSnapshot = false,
                    ActualReps = log.RepsDone,
                    ActualWeight = log.WeightUsed,
                    IsCompleted = true,
                }).ToListAsync(ct);

        var planIds = cycles.Select(c => c.WorkoutPlanId)
            .Concat(sessions.Where(s => s.WorkoutPlanId.HasValue).Select(s => s.WorkoutPlanId!.Value))
            .Distinct()
            .ToList();
        var planNames = planIds.Count == 0
            ? new Dictionary<int, string>()
            : await _db.WorkoutPlans.AsNoTracking()
                .Where(p => planIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, p => p.Name, ct);

        var attendance = await _db.AttendanceLogs.AsNoTracking()
            .Where(a => a.UserId == userId && !a.IsDeleted)
            .Select(a => new MemberCycleProgressAttendance { CheckInUtc = a.CheckInTime })
            .ToListAsync(ct);

        var measurements = await _db.BodyMetricsLogs.AsNoTracking()
            .Where(m => m.UserId == userId && !m.IsDeleted)
            .Select(m => new MemberCycleProgressMeasurement
            {
                MeasurementDate = m.MeasurementDate,
                WeightKg = m.WeightKg > 0 ? m.WeightKg : null,
                BodyFatPct = m.BodyFatPct,
                MuscleMassKg = m.MuscleMassKg,
                ChestCm = m.ChestCm,
                WaistCm = m.WaistCm,
                HipsCm = m.HipsCm,
                BicepsCm = m.BicepsCm,
                ThighsCm = m.ThighsCm,
            })
            .ToListAsync(ct);

        var report = MemberCycleProgressRules.Build(new MemberCycleProgressFacts
        {
            AsOfUtc = DateTime.UtcNow,
            UtcOffsetMinutes = utcOffsetMinutes,
            Cycles = cycles,
            Sessions = sessions.Select(s => new MemberCycleProgressSession
            {
                Id = s.Id,
                WorkoutPlanId = s.WorkoutPlanId,
                MemberWorkoutCycleId = s.MemberWorkoutCycleId,
                OccurredUtc = MemberWorkoutHistoryRules.OccurredUtc(s.SessionStartUtc, s.SessionDate),
                WorkoutDate = s.WorkoutDate,
                Status = s.Status,
                IsCompleted = s.IsCompleted,
                HasTrackedRows = trackedSessionIds.Contains(s.Id),
            }).ToList(),
            Sets = tracked.Concat(legacy).Select(row => new MemberCycleProgressSet
            {
                SessionId = row.SessionId,
                Legacy = row.Legacy,
                ExerciseId = row.ExerciseId,
                ExerciseName = row.ExerciseName,
                NameIsSnapshot = row.NameIsSnapshot,
                TargetReps = row.TargetReps,
                TargetWeight = row.TargetWeight,
                ActualReps = row.ActualReps,
                ActualWeight = row.ActualWeight,
                IsCompleted = row.IsCompleted,
            }).ToList(),
            Attendance = attendance,
            Measurements = measurements,
            PlanNames = planNames,
        });

        report.RecordedCompletedWorkouts = sessions.Count(s => s.IsCompleted);
        await AttachCurrentProgramAsync(report, userId, utcOffsetMinutes, ct);
        await _checkpoints.AttachAsync(report, userId, utcOffsetMinutes, ct);
        return report;
    }

    private async Task AttachCurrentProgramAsync(
        MemberCycleProgressReportDto report,
        int userId,
        int utcOffsetMinutes,
        CancellationToken ct)
    {
        var planId = await _db.UserSchedules.AsNoTracking()
            .Where(s => s.UserId == userId && s.IsActive && !s.IsDeleted)
            .OrderByDescending(s => s.CreatedDate)
            .Select(s => (int?)s.WorkoutPlanId)
            .FirstOrDefaultAsync(ct);
        if (planId is null or <= 0)
            return;

        var plan = await _db.WorkoutPlans.AsNoTracking()
            .Where(p => p.Id == planId.Value && !p.IsDeleted)
            .Select(p => new { p.Name, p.DurationDays })
            .FirstOrDefaultAsync(ct);
        if (plan == null)
            return;

        report.AssignedProgramName = plan.Name;
        report.ProgramDurationDays = plan.DurationDays > 0 ? plan.DurationDays : null;

        var currentCycle = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => c.UserId == userId && c.WorkoutPlanId == planId.Value && !c.IsDeleted)
            .OrderByDescending(c => c.CycleNumber)
            .Select(c => (int?)c.CycleNumber)
            .FirstOrDefaultAsync(ct);
        report.CurrentWorkoutCycle = currentCycle ?? 1;

        try
        {
            var resolved = await _scheduleResolver.ResolveForUserAsync(
                planId.Value,
                userId,
                DateTime.UtcNow,
                utcOffsetMinutes,
                ct);
            report.CurrentProgramWeek = resolved.Resolved.CurrentProgramWeek;
            report.CurrentProgramDay = resolved.Resolved.CurrentProgramDay;
        }
        catch (Exception)
        {
            // Week and day stay unset when the assigned plan cannot be resolved.
        }
    }

    private async Task<bool> HasActiveCoachAssignmentAsync(int? callerUserId, int memberUserId, CancellationToken ct)
    {
        if (!callerUserId.HasValue || memberUserId <= 0)
            return false;
        var trainerId = await _db.Trainers.AsNoTracking()
            .Where(t => t.UserId == callerUserId.Value && !t.IsDeleted)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync(ct);
        if (!trainerId.HasValue)
            return false;
        return await _db.UserInstructors.AsNoTracking()
            .AnyAsync(ui => ui.TrainerId == trainerId.Value
                && ui.UserId == memberUserId
                && !ui.IsDeleted
                && ui.IsActive
                && !ui.EndDate.HasValue, ct);
    }

    private sealed class SetRow
    {
        public int SessionId { get; init; }
        public bool Legacy { get; init; }
        public int ExerciseId { get; init; }
        public string ExerciseName { get; init; } = "";
        public bool NameIsSnapshot { get; init; }
        public int? TargetReps { get; init; }
        public decimal? TargetWeight { get; init; }
        public int? ActualReps { get; init; }
        public decimal? ActualWeight { get; init; }
        public bool IsCompleted { get; init; }
    }
}
