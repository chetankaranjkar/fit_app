/// Server comparison of workout cycles. Nulls stay missing; they are not zeros.
class CycleProgressReport {
  const CycleProgressReport({
    required this.emptyMessage,
    required this.periods,
    required this.comparisons,
    this.assignedProgramName,
    this.programDurationDays,
    this.currentWorkoutCycle,
    this.currentProgramWeek,
    this.currentProgramDay,
    this.recordedCompletedWorkouts = 0,
    this.checkpoints = const [],
    this.checkpointComparisons = const [],
    this.review,
  });

  final String? emptyMessage;
  final String? assignedProgramName;
  final int? programDurationDays;
  final int? currentWorkoutCycle;
  final int? currentProgramWeek;
  final int? currentProgramDay;
  final int recordedCompletedWorkouts;
  final List<CyclePeriod> periods;
  final List<CycleComparison> comparisons;
  final List<WorkoutCheckpoint> checkpoints;
  final List<CheckpointComparison> checkpointComparisons;
  final TransformationReview? review;

  factory CycleProgressReport.fromJson(Map<String, dynamic> json) {
    return CycleProgressReport(
      emptyMessage: json['emptyMessage'] as String?,
      assignedProgramName: json['assignedProgramName'] as String?,
      programDurationDays: json['programDurationDays'] as int?,
      currentWorkoutCycle: json['currentWorkoutCycle'] as int?,
      currentProgramWeek: json['currentProgramWeek'] as int?,
      currentProgramDay: json['currentProgramDay'] as int?,
      recordedCompletedWorkouts: json['recordedCompletedWorkouts'] as int? ?? 0,
      periods: _list(json['periods']).map((row) => CyclePeriod.fromJson(row)).toList(),
      comparisons: _list(json['comparisons']).map((row) => CycleComparison.fromJson(row)).toList(),
      checkpoints: _list(json['checkpoints']).map(WorkoutCheckpoint.fromJson).toList(),
      checkpointComparisons: _list(json['checkpointComparisons']).map(CheckpointComparison.fromJson).toList(),
      review: json['review'] is Map<String, dynamic> ? TransformationReview.fromJson(json['review'] as Map<String, dynamic>) : null,
    );
  }

  static String recorded(num? value, String? unit) {
    if (value == null) return 'Not recorded';
    final shown = value == value.roundToDouble() ? value.toStringAsFixed(0) : value.toStringAsFixed(1);
    if (unit == null || unit.isEmpty) return shown;
    return '$shown $unit';
  }

  static String change(num? value, String? unit) {
    if (value == null) return 'Not compared';
    final sign = value > 0 ? '+' : '';
    return '$sign${recorded(value, unit)}';
  }
}

class CyclePeriod {
  const CyclePeriod({
    required this.key,
    required this.label,
    required this.planName,
    required this.reason,
    required this.windowKnown,
    required this.recordedVisitDays,
    required this.completedWorkouts,
    required this.recordedVolume,
    required this.volumeComparable,
    required this.volumeNote,
    required this.measurements,
    required this.exercises,
  });

  final String key;
  final String label;
  final String planName;
  final String? reason;
  final bool windowKnown;
  final int? recordedVisitDays;
  final int completedWorkouts;
  final double? recordedVolume;
  final bool volumeComparable;
  final String volumeNote;
  final List<CycleMeasurement> measurements;
  final List<CycleExercise> exercises;

  factory CyclePeriod.fromJson(Map<String, dynamic> json) => CyclePeriod(
        key: json['key'] as String? ?? '',
        label: json['label'] as String? ?? '',
        planName: json['planName'] as String? ?? '',
        reason: json['reason'] as String?,
        windowKnown: json['windowKnown'] == true,
        recordedVisitDays: json['recordedVisitDays'] as int?,
        completedWorkouts: json['completedWorkouts'] as int? ?? 0,
        recordedVolume: (json['recordedVolume'] as num?)?.toDouble(),
        volumeComparable: json['volumeComparable'] == true,
        volumeNote: json['volumeNote'] as String? ?? '',
        measurements: _list(json['measurements']).map(CycleMeasurement.fromJson).toList(),
        exercises: _list(json['exercises']).map(CycleExercise.fromJson).toList(),
      );

  CycleMeasurement? measurement(String metric) {
    for (final row in measurements) {
      if (row.metric == metric) return row;
    }
    return null;
  }
}

class CycleExercise {
  const CycleExercise({
    required this.exerciseId,
    required this.exerciseName,
    required this.unit,
    required this.assignedTarget,
    required this.assignedTargetsVary,
    required this.recordedBest,
  });

  final int exerciseId;
  final String exerciseName;
  final String unit;
  final double? assignedTarget;
  final bool assignedTargetsVary;
  final double? recordedBest;

  factory CycleExercise.fromJson(Map<String, dynamic> json) => CycleExercise(
        exerciseId: json['exerciseId'] as int? ?? 0,
        exerciseName: json['exerciseName'] as String? ?? '',
        unit: json['unit'] as String? ?? '',
        assignedTarget: (json['assignedTarget'] as num?)?.toDouble(),
        assignedTargetsVary: json['assignedTargetsVary'] == true,
        recordedBest: (json['recordedBest'] as num?)?.toDouble(),
      );
}

class CycleMeasurement {
  const CycleMeasurement({
    required this.metric,
    required this.unit,
    required this.latestRecorded,
    required this.recordedChange,
    required this.note,
  });

  final String metric;
  final String unit;
  final double? latestRecorded;
  final double? recordedChange;
  final String? note;

  factory CycleMeasurement.fromJson(Map<String, dynamic> json) => CycleMeasurement(
        metric: json['metric'] as String? ?? '',
        unit: json['unit'] as String? ?? '',
        latestRecorded: (json['latestRecorded'] as num?)?.toDouble(),
        recordedChange: (json['recordedChange'] as num?)?.toDouble(),
        note: json['note'] as String?,
      );
}

class CycleComparison {
  const CycleComparison({
    required this.earlierLabel,
    required this.laterLabel,
    required this.planName,
    required this.exercises,
    required this.measurements,
  });

  final String earlierLabel;
  final String laterLabel;
  final String planName;
  final List<CycleExerciseComparison> exercises;
  final List<CycleMeasurementComparison> measurements;

  factory CycleComparison.fromJson(Map<String, dynamic> json) => CycleComparison(
        earlierLabel: json['earlierLabel'] as String? ?? '',
        laterLabel: json['laterLabel'] as String? ?? '',
        planName: json['planName'] as String? ?? '',
        exercises: _list(json['exercises']).map(CycleExerciseComparison.fromJson).toList(),
        measurements: _list(json['measurements']).map(CycleMeasurementComparison.fromJson).toList(),
      );
}

class CycleExerciseComparison {
  const CycleExerciseComparison({
    required this.exerciseName,
    required this.earlierExerciseName,
    required this.unit,
    required this.comparable,
    required this.reason,
    required this.earlierRecorded,
    required this.laterRecorded,
    required this.recordedChange,
    required this.earlierAssignedTarget,
    required this.laterAssignedTarget,
  });

  final String exerciseName;
  final String? earlierExerciseName;
  final String unit;
  final bool comparable;
  final String? reason;
  final double? earlierRecorded;
  final double? laterRecorded;
  final double? recordedChange;
  final double? earlierAssignedTarget;
  final double? laterAssignedTarget;

  factory CycleExerciseComparison.fromJson(Map<String, dynamic> json) => CycleExerciseComparison(
        exerciseName: json['exerciseName'] as String? ?? '',
        earlierExerciseName: json['earlierExerciseName'] as String?,
        unit: json['unit'] as String? ?? '',
        comparable: json['comparable'] == true,
        reason: json['reason'] as String?,
        earlierRecorded: (json['earlierRecorded'] as num?)?.toDouble(),
        laterRecorded: (json['laterRecorded'] as num?)?.toDouble(),
        recordedChange: (json['recordedChange'] as num?)?.toDouble(),
        earlierAssignedTarget: (json['earlierAssignedTarget'] as num?)?.toDouble(),
        laterAssignedTarget: (json['laterAssignedTarget'] as num?)?.toDouble(),
      );
}

class CycleMeasurementComparison {
  const CycleMeasurementComparison({
    required this.metric,
    required this.unit,
    required this.comparable,
    required this.reason,
    required this.earlierRecorded,
    required this.laterRecorded,
    required this.recordedChange,
  });

  final String metric;
  final String unit;
  final bool comparable;
  final String? reason;
  final double? earlierRecorded;
  final double? laterRecorded;
  final double? recordedChange;

  factory CycleMeasurementComparison.fromJson(Map<String, dynamic> json) => CycleMeasurementComparison(
        metric: json['metric'] as String? ?? '',
        unit: json['unit'] as String? ?? '',
        comparable: json['comparable'] == true,
        reason: json['reason'] as String?,
        earlierRecorded: (json['earlierRecorded'] as num?)?.toDouble(),
        laterRecorded: (json['laterRecorded'] as num?)?.toDouble(),
        recordedChange: (json['recordedChange'] as num?)?.toDouble(),
      );
}

class WorkoutCheckpoint {
  const WorkoutCheckpoint({
    required this.id,
    required this.label,
    required this.scheduledDate,
    required this.status,
    this.cycleNumber,
    this.recordedDate,
    this.bodyMetricsLogId,
    this.photoSetKey,
  });

  final int id;
  final String label;
  final String scheduledDate;
  final String status;
  final int? cycleNumber;
  final String? recordedDate;
  final int? bodyMetricsLogId;
  final String? photoSetKey;

  factory WorkoutCheckpoint.fromJson(Map<String, dynamic> json) => WorkoutCheckpoint(
        id: json['id'] as int? ?? 0,
        label: json['label'] as String? ?? '',
        scheduledDate: json['scheduledDate'] as String? ?? '',
        status: json['status'] as String? ?? '',
        cycleNumber: json['cycleNumber'] as int?,
        recordedDate: json['recordedDate'] as String?,
        bodyMetricsLogId: json['bodyMetricsLogId'] as int?,
        photoSetKey: json['photoSetKey'] as String?,
      );
}

class CheckpointComparison {
  const CheckpointComparison({
    required this.key,
    required this.label,
    required this.measurements,
    this.earlierDate,
    this.laterDate,
  });

  final String key;
  final String label;
  final String? earlierDate;
  final String? laterDate;
  final List<CycleMeasurementComparison> measurements;

  factory CheckpointComparison.fromJson(Map<String, dynamic> json) => CheckpointComparison(
        key: json['key'] as String? ?? '',
        label: json['label'] as String? ?? '',
        earlierDate: json['earlierDate'] as String?,
        laterDate: json['laterDate'] as String?,
        measurements: _list(json['measurements']).map(CycleMeasurementComparison.fromJson).toList(),
      );
}

class TransformationReview {
  const TransformationReview({
    required this.circumferenceChanges,
    required this.progressPhotoCount,
    required this.trainerAssessmentNotes,
    this.weightChange,
    this.muscleMassChange,
    this.bodyFatChange,
    this.exercisePerformance,
    this.workoutConsistency,
    this.attendance,
  });

  final String? weightChange;
  final String? muscleMassChange;
  final String? bodyFatChange;
  final List<String> circumferenceChanges;
  final String? exercisePerformance;
  final String? workoutConsistency;
  final String? attendance;
  final int progressPhotoCount;
  final List<String> trainerAssessmentNotes;

  factory TransformationReview.fromJson(Map<String, dynamic> json) => TransformationReview(
        weightChange: json['weightChange'] as String?,
        muscleMassChange: json['muscleMassChange'] as String?,
        bodyFatChange: json['bodyFatChange'] as String?,
        circumferenceChanges: (json['circumferenceChanges'] as List?)?.map((row) => row.toString()).toList() ?? const [],
        exercisePerformance: json['exercisePerformance'] as String?,
        workoutConsistency: json['workoutConsistency'] as String?,
        attendance: json['attendance'] as String?,
        progressPhotoCount: json['progressPhotoCount'] as int? ?? 0,
        trainerAssessmentNotes: (json['trainerAssessmentNotes'] as List?)?.map((row) => row.toString()).toList() ?? const [],
      );
}

List<Map<String, dynamic>> _list(Object? value) {
  if (value is! List) return const [];
  return value.whereType<Map>().map((row) => Map<String, dynamic>.from(row)).toList();
}
