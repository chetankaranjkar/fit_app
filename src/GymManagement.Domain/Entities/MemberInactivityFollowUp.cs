namespace GymManagement.Domain.Entities;

/// <summary>
/// Staff note for one inactivity episode. Recording a note does not message the member or change a workout.
/// </summary>
public class MemberInactivityFollowUp : BaseEntity
{
    public int UserId { get; set; }
    /// <summary>Kind, last-attendance date or "none", and threshold. A new visit starts a new key.</summary>
    public string EpisodeKey { get; set; } = string.Empty;
    public int ThresholdDays { get; set; }
    public string Outcome { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public int RecordedByUserId { get; set; }

    public User? User { get; set; }
    public User? RecordedByUser { get; set; }
}
