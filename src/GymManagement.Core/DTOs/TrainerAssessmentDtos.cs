namespace GymManagement.Core.DTOs;

public sealed class TrainerMemberAssessmentDto
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public int TrainerUserId { get; init; }
    public string? TrainerName { get; init; }
    public int? MemberWorkoutCycleId { get; init; }
    public string AssessmentDate { get; init; } = "";
    public string? ProgressObservations { get; init; }
    public string? TechniqueObservations { get; init; }
    public string? StrengthEnduranceChanges { get; init; }
    public string? WorkoutAdherence { get; init; }
    public string? RecoveryFeedback { get; init; }
    public string? MemberReportedConcerns { get; init; }
    public string? NextProgramRecommendations { get; init; }
    public string? NextAssessmentDate { get; init; }
    public string CreatedAtUtc { get; init; } = "";
}

public sealed class SaveTrainerMemberAssessmentDto
{
    public DateTime? AssessmentDate { get; set; }
    public int? MemberWorkoutCycleId { get; set; }
    public string? ProgressObservations { get; set; }
    public string? TechniqueObservations { get; set; }
    public string? StrengthEnduranceChanges { get; set; }
    public string? WorkoutAdherence { get; set; }
    public string? RecoveryFeedback { get; set; }
    public string? MemberReportedConcerns { get; set; }
    public string? NextProgramRecommendations { get; set; }
    public DateTime? NextAssessmentDate { get; set; }
}

public sealed class TrainerAssessmentQueueItemDto
{
    public int UserId { get; init; }
    public string MemberName { get; init; } = "";
    public string QueueStatus { get; init; } = "";
    public string? LastMeasurementDate { get; init; }
    public decimal? LastRecordedWeightKg { get; init; }
    public string? LastWorkoutDate { get; init; }
    public string? LatestCheckpointLabel { get; init; }
    public string? LatestCheckpointStatus { get; init; }
    public string? NextAssessmentDate { get; init; }
}

public sealed class TrainerAssessmentQueueDto
{
    public IReadOnlyList<TrainerAssessmentQueueItemDto> RequiringAssessment { get; init; } = Array.Empty<TrainerAssessmentQueueItemDto>();
    public IReadOnlyList<TrainerAssessmentQueueItemDto> Upcoming { get; init; } = Array.Empty<TrainerAssessmentQueueItemDto>();
    public IReadOnlyList<TrainerAssessmentQueueItemDto> Overdue { get; init; } = Array.Empty<TrainerAssessmentQueueItemDto>();
}

public sealed class MemberSelfReportDto
{
    public int Id { get; init; }
    public string Source { get; init; } = "Self-reported";
    public string RecordedAtUtc { get; init; } = "";
    public int? EnergyLevel { get; init; }
    public int? SleepQuality { get; init; }
    public int? MuscleSoreness { get; init; }
    public int? WorkoutDifficulty { get; init; }
    public int? Recovery { get; init; }
    public string? PersonalNotes { get; init; }
}

public sealed class SaveMemberSelfReportDto
{
    public int? EnergyLevel { get; set; }
    public int? SleepQuality { get; set; }
    public int? MuscleSoreness { get; set; }
    public int? WorkoutDifficulty { get; set; }
    public int? Recovery { get; set; }
    public string? PersonalNotes { get; set; }
    public string? ClientRequestId { get; set; }
    public int? UtcOffsetMinutes { get; set; }
}

public sealed class TransformationAnalyticsDto
{
    public int ActiveTransformationPrograms { get; init; }
    public int ScheduledCheckpoints { get; init; }
    public int CompletedCheckpoints { get; init; }
    public decimal? AssessmentCompletionRatePercent { get; init; }
    public int OverdueTrainerReviews { get; init; }
    public int MembersWithRecentWorkout { get; init; }
    public int MembersWithRecentCheckIn { get; init; }
    public IReadOnlyList<TransformationEngagementPointDto> EngagementTrend { get; init; } = Array.Empty<TransformationEngagementPointDto>();
}

public sealed class TransformationEngagementPointDto
{
    public string Date { get; init; } = "";
    public int CompletedWorkouts { get; init; }
    public int CheckIns { get; init; }
}
