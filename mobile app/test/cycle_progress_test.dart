import 'package:flutter_test/flutter_test.dart';
import 'package:pulsefit/features/progress/cycle_progress.dart';

void main() {
  test('missing recorded values stay null and are not shown as zero', () {
    final report = CycleProgressReport.fromJson({
      'periods': [
        {
          'key': 'cycle:2',
          'label': 'Cycle 2 · restart',
          'planName': 'Strength',
          'windowKnown': true,
          'recordedVisitDays': 0,
          'completedWorkouts': 1,
          'recordedVolume': null,
          'volumeComparable': false,
          'volumeNote': 'Volume is incomplete because some completed sets are missing weight or reps.',
          'measurements': [],
          'exercises': [
            {
              'exerciseId': 3,
              'exerciseName': 'Back squat',
              'unit': 'kg',
              'assignedTarget': 70,
              'assignedTargetsVary': false,
              'recordedBest': null,
            }
          ],
        }
      ],
      'comparisons': [
        {
          'earlierLabel': 'Before the first restart',
          'laterLabel': 'Cycle 2 · restart',
          'planName': 'Strength',
          'exercises': [
            {
              'exerciseName': 'Back squat',
              'unit': 'kg',
              'comparable': false,
              'reason': 'Not recorded in both cycles',
              'earlierRecorded': 80,
              'laterRecorded': null,
              'recordedChange': null,
              'earlierAssignedTarget': 60,
              'laterAssignedTarget': 70,
            }
          ],
          'measurements': [],
        }
      ],
    });

    final exercise = report.periods.single.exercises.single;
    expect(exercise.recordedBest, isNull);
    expect(CycleProgressReport.recorded(exercise.recordedBest, 'kg'), 'Not recorded');
    expect(CycleProgressReport.recorded(exercise.assignedTarget, 'kg'), '70 kg');
    final compared = report.comparisons.single.exercises.single;
    expect(compared.recordedChange, isNull);
    expect(CycleProgressReport.change(compared.recordedChange, 'kg'), 'Not compared');
    expect(report.periods.single.recordedVisitDays, 0);
  });
}