namespace GymManagement.Core.Workouts;

/// <summary>Inputs for choosing a member's program start. The schedule resolver uses this and does not invent a second clock.</summary>
public sealed class MemberWorkoutCycleAnchor
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public int WorkoutPlanId { get; init; }
    public int CycleNumber { get; init; }
    public DateTime AnchorDate { get; init; }
    public string Reason { get; init; } = "";
    public bool IsDeleted { get; init; }
    public bool IsCurrent { get; init; }
    public int? PreviousCycleId { get; init; }
}

public static class MemberWorkoutCycleClock
{
    public static DateTime LocalDate(DateTime utc, int utcOffsetMinutes) =>
        utc.AddMinutes(utcOffsetMinutes).Date;

    /// <summary>
    /// UTC instant whose local calendar date, after adding <paramref name="utcOffsetMinutes"/>, is <paramref name="anchorDate"/>.
    /// </summary>
    public static DateTime ToProgramStartUtc(DateTime anchorDate, int utcOffsetMinutes)
    {
        var localMidnight = DateTime.SpecifyKind(anchorDate.Date, DateTimeKind.Utc);
        return localMidnight.AddMinutes(-utcOffsetMinutes);
    }

    public static MemberWorkoutCycleAnchor? SelectEffectiveAnchor(
        IEnumerable<MemberWorkoutCycleAnchor> cycles,
        int userId,
        int workoutPlanId,
        DateTime asOfUtc,
        int utcOffsetMinutes)
    {
        var asOfLocal = LocalDate(asOfUtc, utcOffsetMinutes);
        return cycles
            .Where(c => !c.IsDeleted && c.UserId == userId && c.WorkoutPlanId == workoutPlanId)
            .Where(c => c.AnchorDate.Date <= asOfLocal)
            .OrderByDescending(c => c.AnchorDate.Date)
            .ThenByDescending(c => c.CycleNumber)
            .ThenByDescending(c => c.Id)
            .FirstOrDefault();
    }

    /// <summary>
    /// Current cycle anchor, otherwise the earliest active schedule created date, otherwise the plan created date.
    /// A future anchor is ignored so the member keeps the previous clock until that local date.
    /// </summary>
    public static DateTime ResolveProgramStartDate(
        IEnumerable<MemberWorkoutCycleAnchor> cycles,
        int userId,
        int workoutPlanId,
        DateTime? earliestActiveScheduleCreatedUtc,
        DateTime planCreatedUtc,
        DateTime asOfUtc,
        int utcOffsetMinutes)
    {
        var effective = SelectEffectiveAnchor(cycles, userId, workoutPlanId, asOfUtc, utcOffsetMinutes);
        if (effective != null)
            return ToProgramStartUtc(effective.AnchorDate, utcOffsetMinutes);
        return earliestActiveScheduleCreatedUtc ?? planCreatedUtc;
    }
}
