using System.Globalization;
using GymManagement.Core.DTOs;
using GymManagement.Core.Exceptions;
using GymManagement.Core.Services;
using GymManagement.Core.Workouts;
using GymManagement.Domain.Entities;
using GymManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Infrastructure.Services;

public sealed class MemberWorkoutRestartService : IMemberWorkoutRestartService
{
    private readonly ApplicationDbContext _db;
    private readonly WorkoutPlanScheduleResolver _resolver;

    public MemberWorkoutRestartService(ApplicationDbContext db, WorkoutPlanScheduleResolver resolver)
    {
        _db = db;
        _resolver = resolver;
    }

    public async Task<MemberWorkoutCycleStatusDto> GetStatusAsync(
        int userId, int planId, int utcOffsetMinutes, CancellationToken ct = default)
    {
        var offsetError = MemberWorkoutRestartRules.ValidateOffset(utcOffsetMinutes);
        if (offsetError != null)
            throw new BadRequestException(offsetError);

        var plan = await _db.WorkoutPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId, ct)
            ?? throw new NotFoundException("Workout plan not found.");
        if (!await _db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, ct))
            throw new NotFoundException("Member not found.");

        var now = DateTime.UtcNow;
        var resolved = await _resolver.ResolveForUserAsync(planId, userId, now, utcOffsetMinutes, ct);
        var cycles = await _db.MemberWorkoutCycles.AsNoTracking()
            .Where(c => c.UserId == userId && c.WorkoutPlanId == planId)
            .ToListAsync(ct);
        var localToday = MemberWorkoutCycleClock.LocalDate(now, utcOffsetMinutes);
        var scheduled = cycles
            .Where(c => c.AnchorDate.Date > localToday)
            .OrderBy(c => c.AnchorDate)
            .ThenBy(c => c.CycleNumber)
            .FirstOrDefault();
        var effective = resolved.MemberWorkoutCycleId is int cycleId
            ? cycles.FirstOrDefault(c => c.Id == cycleId)
            : null;

        return new MemberWorkoutCycleStatusDto
        {
            PlanName = plan.Name,
            EffectiveCycleId = effective?.Id,
            EffectiveCycleNumber = effective?.CycleNumber,
            EffectiveAnchorDate = effective == null ? null : DateOnly.FromDateTime(effective.AnchorDate),
            ScheduledCycleId = scheduled?.Id,
            ScheduledAnchorDate = scheduled == null ? null : DateOnly.FromDateTime(scheduled.AnchorDate),
            CurrentProgramDay = resolved.Resolved.CurrentProgramDay,
            CurrentProgramWeek = resolved.Resolved.CurrentProgramWeek,
            ResolvedTemplateWeekNumber = resolved.Resolved.ResolvedTemplateWeekNumber,
        };
    }

    public async Task<RestartMemberWorkoutResultDto> RestartAsync(
        int userId,
        int planId,
        RestartMemberWorkoutRequestDto request,
        int startedByUserId,
        CancellationToken ct = default)
    {
        var reasonError = MemberWorkoutRestartRules.ValidateReason(request.Reason);
        if (reasonError != null)
            throw new BadRequestException(reasonError);
        var offsetError = MemberWorkoutRestartRules.ValidateOffset(request.UtcOffsetMinutes);
        if (offsetError != null)
            throw new BadRequestException(offsetError);
        if (string.IsNullOrWhiteSpace(request.RestartDate)
            || !DateOnly.TryParseExact(
                request.RestartDate.Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var restartDate))
        {
            throw new BadRequestException(MemberWorkoutRestartRules.RestartDateRequiredMessage);
        }

        if (!await _db.Users.AsNoTracking().AnyAsync(u => u.Id == userId, ct))
            throw new NotFoundException("Member not found.");
        var plan = await _db.WorkoutPlans.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == planId, ct)
            ?? throw new NotFoundException("Workout plan not found.");

        var hasSchedule = await _db.UserSchedules.AsNoTracking().AnyAsync(
            s => s.UserId == userId && s.WorkoutPlanId == planId && s.IsActive, ct);
        var personal = plan.PlanType == WorkoutPlanTypes.Personal && plan.AssignedToUserId == userId;
        if (!MemberWorkoutRestartRules.HasRestartableAssignment(hasSchedule, personal))
            throw new BadRequestException(MemberWorkoutRestartRules.AssignmentRequiredMessage);

        await MemberTrainingEligibilityGuard.EnsureCanAssignWorkoutOrDietAsync(_db, userId);

        var anchorDate = restartDate.ToDateTime(TimeOnly.MinValue);
        var reason = request.Reason!.Trim();
        var offset = request.UtcOffsetMinutes;
        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(ct);
            try
            {
                var now = DateTime.UtcNow;
                var rows = await _db.MemberWorkoutCycles
                    .Where(c => c.UserId == userId && c.WorkoutPlanId == planId)
                    .ToListAsync(ct);
                var inProgress = await _db.WorkoutSessions.AnyAsync(
                    s => s.UserId == userId
                         && s.WorkoutPlanId == planId
                         && s.Status == WorkoutSessionStatus.InProgress,
                    ct);
                var evaluation = MemberWorkoutRestartRules.Evaluate(
                    anchorDate,
                    reason,
                    now,
                    offset,
                    inProgress,
                    rows.Select(ToAnchor).ToList(),
                    userId,
                    planId);

                if (evaluation.Outcome is MemberWorkoutRestartOutcome.BlockedByInProgressSession
                    or MemberWorkoutRestartOutcome.ConflictDifferentReason)
                {
                    throw new ConflictException(evaluation.Error ?? "Restart was not saved.");
                }

                if (evaluation.Outcome == MemberWorkoutRestartOutcome.Idempotent)
                {
                    var existing = rows.First(c => c.Id == evaluation.MatchingCycleId);
                    await tx.CommitAsync(ct);
                    return await BuildResultAsync(existing, userId, planId, offset, alreadyRecorded: true, ct);
                }

                if (evaluation.TakesEffectImmediately)
                {
                    var hadCurrent = false;
                    foreach (var row in rows.Where(r => r.IsCurrent))
                    {
                        hadCurrent = true;
                        row.IsCurrent = false;
                        row.UpdatedDate = now;
                    }

                    if (hadCurrent)
                        await _db.SaveChangesAsync(ct);
                }

                var created = new MemberWorkoutCycle
                {
                    UserId = userId,
                    WorkoutPlanId = planId,
                    CycleNumber = evaluation.NextCycleNumber,
                    AnchorUtc = evaluation.AnchorUtc,
                    AnchorDate = evaluation.AnchorDate,
                    StartedByUserId = startedByUserId,
                    Reason = evaluation.Reason,
                    IsCurrent = evaluation.TakesEffectImmediately,
                    PreviousCycleId = evaluation.PreviousCycleId,
                    CreatedDate = now,
                };
                _db.MemberWorkoutCycles.Add(created);
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return await BuildResultAsync(created, userId, planId, offset, alreadyRecorded: false, ct);
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                _db.ChangeTracker.Clear();
                var existing = await _db.MemberWorkoutCycles
                    .Where(c => c.UserId == userId && c.WorkoutPlanId == planId && c.AnchorDate == anchorDate.Date)
                    .OrderByDescending(c => c.Id)
                    .FirstOrDefaultAsync(ct);
                if (existing != null && MemberWorkoutRestartRules.ReasonsMatch(existing.Reason, reason))
                    return await BuildResultAsync(existing, userId, planId, offset, alreadyRecorded: true, ct);
                if (existing != null)
                    throw new ConflictException(MemberWorkoutRestartRules.DuplicateDateMessage);
                throw new ConflictException(MemberWorkoutRestartRules.ConcurrentRestartMessage);
            }
        });
    }

    private async Task<RestartMemberWorkoutResultDto> BuildResultAsync(
        MemberWorkoutCycle cycle,
        int userId,
        int planId,
        int utcOffsetMinutes,
        bool alreadyRecorded,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var scheduled = !MemberWorkoutRestartRules.TakesEffectImmediately(cycle.AnchorDate, now, utcOffsetMinutes);
        var resolved = await _resolver.ResolveForUserAsync(planId, userId, now, utcOffsetMinutes, ct);
        var day = resolved.Resolved.CurrentProgramDay;
        var week = resolved.Resolved.CurrentProgramWeek;
        return new RestartMemberWorkoutResultDto
        {
            CycleId = cycle.Id,
            PreviousCycleId = cycle.PreviousCycleId,
            CycleNumber = cycle.CycleNumber,
            AnchorUtc = cycle.AnchorUtc,
            AnchorDate = DateOnly.FromDateTime(cycle.AnchorDate),
            Scheduled = scheduled,
            AlreadyRecorded = alreadyRecorded,
            Message = MemberWorkoutRestartRules.BuildRestartMessage(
                scheduled, cycle.AnchorDate, day, week, alreadyRecorded),
            CurrentProgramDay = day,
            CurrentProgramWeek = week,
            ResolvedTemplateWeekNumber = resolved.Resolved.ResolvedTemplateWeekNumber,
        };
    }

    private static MemberWorkoutCycleAnchor ToAnchor(MemberWorkoutCycle cycle) => new()
    {
        Id = cycle.Id,
        UserId = cycle.UserId,
        WorkoutPlanId = cycle.WorkoutPlanId,
        CycleNumber = cycle.CycleNumber,
        AnchorDate = cycle.AnchorDate,
        Reason = cycle.Reason,
        IsDeleted = cycle.IsDeleted,
        IsCurrent = cycle.IsCurrent,
        PreviousCycleId = cycle.PreviousCycleId,
    };
}
