namespace GymManagement.Domain.Entities;

/// <summary>Deduped transformation reminder delivery history. Messages never include measurements or photos.</summary>
public class TransformationReminderLog : BaseEntity
{
    public int UserId { get; set; }
    public string ReminderType { get; set; } = string.Empty;
    public string DedupKey { get; set; } = string.Empty;
    public string Channel { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime LocalDate { get; set; }
    public int UtcOffsetMinutes { get; set; }

    public User? User { get; set; }
}
