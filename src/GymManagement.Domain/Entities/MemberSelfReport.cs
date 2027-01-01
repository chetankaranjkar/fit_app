namespace GymManagement.Domain.Entities;

/// <summary>
/// Optional member self-report. Values are personal feedback, not measured body data.
/// </summary>
public class MemberSelfReport : BaseEntity
{
    public int UserId { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public int? EnergyLevel { get; set; }
    public int? SleepQuality { get; set; }
    public int? MuscleSoreness { get; set; }
    public int? WorkoutDifficulty { get; set; }
    public int? Recovery { get; set; }
    public string? PersonalNotes { get; set; }
    public string? ClientRequestId { get; set; }

    public User? User { get; set; }
}
