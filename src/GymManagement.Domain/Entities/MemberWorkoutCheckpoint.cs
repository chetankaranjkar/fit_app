namespace GymManagement.Domain.Entities;

/// <summary>
/// Scheduled assessment opportunity inside a member workout cycle.
/// Completing it records the actual measurement date; the scheduled date stays unchanged.
/// </summary>
public class MemberWorkoutCheckpoint : BaseEntity
{
    public int UserId { get; set; }
    public int MemberWorkoutCycleId { get; set; }
    public int DayNumber { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime? RecordedDate { get; set; }
    public int? BodyMetricsLogId { get; set; }
    public string? PhotoSetKey { get; set; }
    public string? Notes { get; set; }
    public string? SkipReason { get; set; }

    public User? User { get; set; }
    public MemberWorkoutCycle? MemberWorkoutCycle { get; set; }
    public BodyMetricsLog? BodyMetricsLog { get; set; }
}
