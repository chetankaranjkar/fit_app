import 'package:flutter/cupertino.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:pulsefit/features/workouts/logic/session_exercise_lines.dart';
import 'package:pulsefit/features/workouts/widgets/swipe_to_complete_set_widget.dart';
import 'package:pulsefit/models/workout_tracking_models.dart';

void main() {
  test('resumed workout uses its snapshot exercises and target sets', () {
    final session = ActiveWorkoutSession.fromJson({
      'sessionId': 12,
      'memberId': 1,
      'workoutPlanId': 7,
      'exercises': [
        {
          'exerciseId': 91,
          'exerciseName': 'Saved press',
          'sets': [
            {
              'id': 101,
              'exerciseId': 91,
              'setNumber': 1,
              'targetReps': 8,
              'targetWeight': 22.5,
              'restSeconds': 90
            },
            {'id': 102, 'exerciseId': 91, 'setNumber': 2, 'targetReps': 8},
          ]
        },
      ],
    });
    final lines = sessionExerciseLines(session);
    expect(lines.single.exerciseId, 91);
    expect(lines.single.exerciseName, 'Saved press');
    expect(lines.single.targetSets, 2);
    expect(lines.single.targetReps, 8);
    expect(lines.single.suggestedWeight, 22.5);
    expect(lines.single.restSeconds, 90);
  });

  for (final fails in [false, true]) {
    testWidgets(
        'swipe does not invent completion when callback ${fails ? 'fails' : 'returns without saving'}',
        (tester) async {
      var calls = 0;
      await tester.pumpWidget(CupertinoApp(
          home: Center(
              child: SizedBox(
        width: 320,
        child: SwipeToCompleteSetWidget(
          enabled: true,
          isLoading: false,
          isCompleted: false,
          validationError: null,
          onCompleteSwipe: () async {
            calls++;
            if (fails) throw StateError('Save failed');
          },
        ),
      ))));
      await tester.drag(
          find.byType(GestureDetector).last, const Offset(300, 0));
      await tester.pumpAndSettle();
      expect(calls, 1);
      expect(find.text('Set completed'), findsNothing);
      await tester.drag(
          find.byType(GestureDetector).last, const Offset(300, 0));
      await tester.pumpAndSettle();
      expect(calls, 2);
    });
  }
}
