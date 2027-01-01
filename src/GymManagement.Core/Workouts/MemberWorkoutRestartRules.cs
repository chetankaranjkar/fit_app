namespace GymManagement.Core.Workouts;

public enum MemberWorkoutRestartOutcome
{
    CreateImmediate,
    CreateScheduled,
    Idempotent,
    BlockedByInProgressSession,
    ConflictDifferentReason,
}

public sealed class MemberWorkoutRestartEvaluation
{
    public MemberWorkoutRestartOutcome Outcome { get; init; }
    public string? Error { get; init; }
    public string Reason { get; init; } = "";
    public DateTime AnchorDate { get; init; }
    public DateTime AnchorUtc { get; init; }
    public bool TakesEffectImmediately { get; init; }
    public int? MatchingCycleId { get; init; }
    public int? PreviousCycleId { get; init; }
    public int NextCycleNumber { get; init; }
}

public static class MemberWorkoutRestartRules
{
    public const int ReasonMaxLength = 500;

    public const string ReasonRequiredMessage = "A reason is required.";
    public const string RestartDateRequiredMessage = "A restart date is required (yyyy-MM-dd).";
    public const string OffsetOutOfRangeMessage = "utcOffsetMinutes must be between -840 and 840.";
    public const string InProgressMessage =
        "A live workout is in progress for this member and plan. Complete or discard that session before restarting.";
    public const string DuplicateDateMessage =
        "A training cycle already exists for this member, plan, and restart date. Use the same reason to retry that restart, or choose a different date.";
    public const string AssignmentRequiredMessage =
        "This member does not have an active assignment for that workout plan.";
    public const string ConcurrentRestartMessage =
        "This restart could not be saved because another cycle was recorded at the same time. Refresh and try again.";

    public static string? ValidateReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return ReasonRequiredMessage;
        if (reason.Trim().Length > ReasonMaxLength)
            return $"Reason must be {ReasonMaxLength} characters or fewer.";
        return null;
    }

    public static string? ValidateOffset(int utcOffsetMinutes) =>
        utcOffsetMinutes is < -840 or > 840 ? OffsetOutOfRangeMessage : null;

    public static bool ReasonsMatch(string? left, string? right) =>
        string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.Ordinal);

    public static bool TakesEffectImmediately(DateTime anchorDate, DateTime asOfUtc, int utcOffsetMinutes) =>
        anchorDate.Date <= MemberWorkoutCycleClock.LocalDate(asOfUtc, utcOffsetMinutes);

    public static bool HasRestartableAssignment(bool hasActiveSchedule, bool isPersonalPlanForUser) =>
        hasActiveSchedule || isPersonalPlanForUser;

    public static MemberWorkoutRestartEvaluation Evaluate(
        DateTime anchorDate,
        string reason,
        DateTime asOfUtc,
        int utcOffsetMinutes,
        bool hasInProgressSession,
        IReadOnlyList<MemberWorkoutCycleAnchor> cycles,
        int userId,
        int workoutPlanId)
    {
        var trimmed = reason.Trim();
        var anchor = anchorDate.Date;
        var immediate = TakesEffectImmediately(anchor, asOfUtc, utcOffsetMinutes);
        var owned = cycles
            .Where(c => !c.IsDeleted && c.UserId == userId && c.WorkoutPlanId == workoutPlanId)
            .ToList();

        var sameDate = owned
            .Where(c => c.AnchorDate.Date == anchor)
            .OrderByDescending(c => c.Id)
            .FirstOrDefault();
        if (sameDate != null)
        {
            if (ReasonsMatch(sameDate.Reason, trimmed))
            {
                return new MemberWorkoutRestartEvaluation
                {
                    Outcome = MemberWorkoutRestartOutcome.Idempotent,
                    Reason = trimmed,
                    AnchorDate = anchor,
                    AnchorUtc = MemberWorkoutCycleClock.ToProgramStartUtc(anchor, utcOffsetMinutes),
                    TakesEffectImmediately = immediate,
                    MatchingCycleId = sameDate.Id,
                    PreviousCycleId = sameDate.PreviousCycleId,
                    NextCycleNumber = sameDate.CycleNumber,
                };
            }

            return new MemberWorkoutRestartEvaluation
            {
                Outcome = MemberWorkoutRestartOutcome.ConflictDifferentReason,
                Error = DuplicateDateMessage,
                Reason = trimmed,
                AnchorDate = anchor,
            };
        }

        if (immediate && hasInProgressSession)
        {
            return new MemberWorkoutRestartEvaluation
            {
                Outcome = MemberWorkoutRestartOutcome.BlockedByInProgressSession,
                Error = InProgressMessage,
                Reason = trimmed,
                AnchorDate = anchor,
                TakesEffectImmediately = true,
            };
        }

        var previous = owned
            .OrderByDescending(c => c.CycleNumber)
            .ThenByDescending(c => c.Id)
            .FirstOrDefault();
        var nextNumber = (previous?.CycleNumber ?? 0) + 1;

        return new MemberWorkoutRestartEvaluation
        {
            Outcome = immediate
                ? MemberWorkoutRestartOutcome.CreateImmediate
                : MemberWorkoutRestartOutcome.CreateScheduled,
            Reason = trimmed,
            AnchorDate = anchor,
            AnchorUtc = MemberWorkoutCycleClock.ToProgramStartUtc(anchor, utcOffsetMinutes),
            TakesEffectImmediately = immediate,
            PreviousCycleId = previous?.Id,
            NextCycleNumber = nextNumber,
        };
    }

    public static string BuildRestartMessage(
        bool scheduled,
        DateTime anchorDate,
        int programDay,
        int programWeek,
        bool alreadyRecorded)
    {
        var date = anchorDate.Date.ToString("yyyy-MM-dd");
        if (scheduled)
        {
            var lead = alreadyRecorded
                ? $"Restart already scheduled for {date}."
                : $"Restart scheduled for {date}.";
            return $"{lead} The member keeps the current program until that date. Today is program day {programDay}, week {programWeek}.";
        }

        var verb = alreadyRecorded ? "Already restarted" : "Restarted";
        return $"{verb} from week 1 on {date}. Today is program day {programDay}, week {programWeek}.";
    }
}
