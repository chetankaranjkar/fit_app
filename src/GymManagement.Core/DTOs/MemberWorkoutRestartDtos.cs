namespace GymManagement.Core.DTOs;

public sealed class RestartMemberWorkoutRequestDto
{
    public string? Reason { get; set; }
    /// <summary>Local calendar date, yyyy-MM-dd. Day 1 of the new cycle is this date.</summary>
    public string? RestartDate { get; set; }
    public int UtcOffsetMinutes { get; set; }
}

public sealed class RestartMemberWorkoutResultDto
{
    public int CycleId { get; set; }
    public int? PreviousCycleId { get; set; }
    public int CycleNumber { get; set; }
    public DateTime AnchorUtc { get; set; }
    public DateOnly AnchorDate { get; set; }
    public bool Scheduled { get; set; }
    public bool AlreadyRecorded { get; set; }
    public string Message { get; set; } = "";
    public int CurrentProgramDay { get; set; }
    public int CurrentProgramWeek { get; set; }
    public int ResolvedTemplateWeekNumber { get; set; }
}

public sealed class MemberWorkoutCycleStatusDto
{
    public string PlanName { get; set; } = "";
    public int? EffectiveCycleId { get; set; }
    public int? EffectiveCycleNumber { get; set; }
    public DateOnly? EffectiveAnchorDate { get; set; }
    public int? ScheduledCycleId { get; set; }
    public DateOnly? ScheduledAnchorDate { get; set; }
    public int CurrentProgramDay { get; set; }
    public int CurrentProgramWeek { get; set; }
    public int ResolvedTemplateWeekNumber { get; set; }
}
