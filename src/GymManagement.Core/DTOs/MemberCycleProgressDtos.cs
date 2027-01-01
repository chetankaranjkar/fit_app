namespace GymManagement.Core.DTOs;

public sealed class MemberCycleProgressReportDto
{
    public string? EmptyMessage { get; init; }
    public string? AssignedProgramName { get; set; }
    public int? ProgramDurationDays { get; set; }
    public int? CurrentWorkoutCycle { get; set; }
    public int? CurrentProgramWeek { get; set; }
    public int? CurrentProgramDay { get; set; }
    public int RecordedCompletedWorkouts { get; set; }
    public IReadOnlyList<MemberCyclePeriodDto> Periods { get; init; } = Array.Empty<MemberCyclePeriodDto>();
    public IReadOnlyList<MemberCycleComparisonDto> Comparisons { get; init; } = Array.Empty<MemberCycleComparisonDto>();
    public IReadOnlyList<MemberWorkoutCheckpointDto> Checkpoints { get; set; } = Array.Empty<MemberWorkoutCheckpointDto>();
    public IReadOnlyList<MemberCheckpointComparisonDto> CheckpointComparisons { get; set; } = Array.Empty<MemberCheckpointComparisonDto>();
    public MemberTransformationReviewDto? Review { get; set; }
}

public sealed class MemberWorkoutCheckpointDto
{
    public int Id { get; init; }
    public int MemberWorkoutCycleId { get; init; }
    public int? CycleNumber { get; init; }
    public int DayNumber { get; init; }
    public string Label { get; init; } = "";
    public string ScheduledDate { get; init; } = "";
    public string Status { get; init; } = "";
    public string? RecordedDate { get; init; }
    public int? BodyMetricsLogId { get; init; }
    public string? PhotoSetKey { get; init; }
    public string? Notes { get; init; }
    public string? SkipReason { get; init; }
}

public sealed class MemberCheckpointComparisonDto
{
    public string Key { get; init; } = "";
    public string Label { get; init; } = "";
    public string? EarlierDate { get; init; }
    public string? LaterDate { get; init; }
    public IReadOnlyList<MemberCycleMeasurementComparisonDto> Measurements { get; init; } = Array.Empty<MemberCycleMeasurementComparisonDto>();
}

public sealed class MemberTransformationReviewDto
{
    public string? WeightChange { get; init; }
    public string? MuscleMassChange { get; init; }
    public string? BodyFatChange { get; init; }
    public IReadOnlyList<string> CircumferenceChanges { get; init; } = Array.Empty<string>();
    public string? ExercisePerformance { get; init; }
    public string? WorkoutConsistency { get; init; }
    public string? Attendance { get; init; }
    public int ProgressPhotoCount { get; init; }
    public IReadOnlyList<string> TrainerAssessmentNotes { get; init; } = Array.Empty<string>();
}

public sealed class CompleteMemberCheckpointDto
{
    public int? BodyMetricsLogId { get; set; }
    public string? PhotoSetKey { get; set; }
    public string? Notes { get; set; }
}

public sealed class SkipMemberCheckpointDto
{
    public string? Reason { get; set; }
}

public sealed class MemberCyclePeriodDto
{
    public string Key { get; init; } = "";
    public int? CycleId { get; init; }
    public int? WorkoutPlanId { get; init; }
    public string PlanName { get; init; } = "";
    public int? CycleNumber { get; init; }
    public string Label { get; init; } = "";
    public string? Reason { get; init; }
    /// <summary>OriginalClock, Restart, Unlinked, or Scheduled.</summary>
    public string Source { get; init; } = "";
    public string? AnchorDate { get; init; }
    public string? WindowEndDate { get; init; }
    public bool WindowKnown { get; init; }
    /// <summary>Distinct recorded check-in days. Null when this period has no date window.</summary>
    public int? RecordedVisitDays { get; init; }
    public int CompletedWorkouts { get; init; }
    public int CompletedSets { get; init; }
    public int TotalSets { get; init; }
    /// <summary>Sum of recorded volume only when every contributing set has weight and reps.</summary>
    public decimal? RecordedVolume { get; init; }
    public bool VolumeComparable { get; init; }
    public string VolumeNote { get; init; } = "";
    public IReadOnlyList<MemberCycleMeasurementDto> Measurements { get; init; } = Array.Empty<MemberCycleMeasurementDto>();
    public IReadOnlyList<MemberCycleExerciseDto> Exercises { get; init; } = Array.Empty<MemberCycleExerciseDto>();
}

public sealed class MemberCycleMeasurementDto
{
    public string Metric { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal? FirstRecorded { get; init; }
    public decimal? LatestRecorded { get; init; }
    /// <summary>Latest minus first. Null when either recorded value is missing. Never a percentage.</summary>
    public decimal? RecordedChange { get; init; }
    public int RecordedCount { get; init; }
    public string? Note { get; init; }
}

public sealed class MemberCycleExerciseDto
{
    public int ExerciseId { get; init; }
    public string ExerciseName { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal? AssignedTarget { get; init; }
    public bool AssignedTargetsVary { get; init; }
    public decimal? RecordedBest { get; init; }
    public string? Note { get; init; }
}

public sealed class MemberCycleComparisonDto
{
    public string EarlierKey { get; init; } = "";
    public string LaterKey { get; init; } = "";
    public string EarlierLabel { get; init; } = "";
    public string LaterLabel { get; init; } = "";
    public string PlanName { get; init; } = "";
    public IReadOnlyList<MemberCycleExerciseComparisonDto> Exercises { get; init; } = Array.Empty<MemberCycleExerciseComparisonDto>();
    public IReadOnlyList<MemberCycleMeasurementComparisonDto> Measurements { get; init; } = Array.Empty<MemberCycleMeasurementComparisonDto>();
}

public sealed class MemberCycleExerciseComparisonDto
{
    public int ExerciseId { get; init; }
    public string ExerciseName { get; init; } = "";
    public string? EarlierExerciseName { get; init; }
    public string Unit { get; init; } = "";
    public bool Comparable { get; init; }
    public string? Reason { get; init; }
    public decimal? EarlierRecorded { get; init; }
    public decimal? LaterRecorded { get; init; }
    public decimal? RecordedChange { get; init; }
    public decimal? EarlierAssignedTarget { get; init; }
    public decimal? LaterAssignedTarget { get; init; }
}

public sealed class MemberCycleMeasurementComparisonDto
{
    public string Metric { get; init; } = "";
    public string Unit { get; init; } = "";
    public bool Comparable { get; init; }
    public string? Reason { get; init; }
    public decimal? EarlierRecorded { get; init; }
    public decimal? LaterRecorded { get; init; }
    public decimal? RecordedChange { get; init; }
}
