import '../../../models/me_models.dart';
import '../../../models/workout_tracking_models.dart';

/// A started workout is a snapshot; today's changing program is not its roster.
List<MeWorkoutExerciseLine> sessionExerciseLines(ActiveWorkoutSession session) {
  return [
    for (var i = 0; i < session.exercises.length; i++)
      if (session.exercises[i].sets.isNotEmpty)
        MeWorkoutExerciseLine(
          planExerciseId: session.exercises[i].exerciseId,
          exerciseId: session.exercises[i].exerciseId,
          exerciseName: session.exercises[i].exerciseName,
          order: i + 1,
          targetSets: session.exercises[i].sets.length,
          targetReps: session.exercises[i].sets.first.targetReps,
          restSeconds: session.exercises[i].sets.first.restSeconds ?? 60,
          suggestedWeight: session.exercises[i].sets.first.targetWeight,
        ),
  ];
}
