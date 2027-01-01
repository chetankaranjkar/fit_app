namespace GymManagement.Domain.Entities;

/// <summary>
/// Trainer coaching observations for an assigned member.
/// These notes are not a medical diagnosis.
/// </summary>
public class TrainerMemberAssessment : BaseEntity
{
    public int UserId { get; set; }
    public int TrainerUserId { get; set; }
    public int? MemberWorkoutCycleId { get; set; }
    public DateTime AssessmentDate { get; set; }
    public string? ProgressObservations { get; set; }
    public string? TechniqueObservations { get; set; }
    public string? StrengthEnduranceChanges { get; set; }
    public string? WorkoutAdherence { get; set; }
    public string? RecoveryFeedback { get; set; }
    public string? MemberReportedConcerns { get; set; }
    public string? NextProgramRecommendations { get; set; }
    public DateTime? NextAssessmentDate { get; set; }

    public User? User { get; set; }
    public User? TrainerUser { get; set; }
    public MemberWorkoutCycle? MemberWorkoutCycle { get; set; }
}
