import 'package:flutter_test/flutter_test.dart';
import 'package:health/health.dart';
import 'package:pulsefit/features/phone_health/health_csv_import.dart';
import 'package:pulsefit/features/phone_health/health_measurement_import.dart';
import 'package:pulsefit/features/phone_health/phone_health_snapshot.dart';
import 'package:pulsefit/features/progress/transformation_analytics.dart';
import 'package:pulsefit/models/me_models.dart';

void main() {
  test('normalizes body fat and distance and keeps missing wearable values empty', () {
    expect(bodyFatPercent(0.182), closeTo(18.2, 0.01));
    expect(bodyFatPercent(18.2), 18.2);
    expect(bodyFatPercent(0), isNull);
    expect(distanceMeters(numericValue: 1500, unit: HealthDataUnit.METER), 1500);
    expect(distanceMeters(numericValue: 1, unit: HealthDataUnit.MILE), closeTo(1609.344, 0.01));

    final snapshot = snapshotFromReadings(
      steps: [DailyStepCount(day: DateTime(2027, 1, 1), count: 5000)],
      weights: const [],
      workouts: [
        PhoneWorkoutReading(
          activity: 'Walking',
          start: DateTime(2027, 1, 1, 7),
          end: DateTime(2027, 1, 1, 7, 40),
        ),
      ],
      distances: [PhoneDistanceSample(meters: 3200, start: DateTime(2027, 1, 1), end: DateTime(2027, 1, 2))],
    );
    expect(snapshot.bloodOxygen, isEmpty);
    expect(snapshot.bodyFat, isEmpty);
    expect(snapshot.walkingDuration.inMinutes, 40);
    expect(snapshot.weeklyDistanceMeters, 3200);
  });

  test('duplicate source record ids are treated as already imported', () {
    expect(
      importedMeasurementAlreadySaved(
        recorded: [(sourceRecordId: 'abc', source: 'HealthConnect')],
        sourceRecordId: 'abc',
      ),
      isTrue,
    );
    expect(
      importedMeasurementAlreadySaved(
        recorded: [(sourceRecordId: 'abc', source: 'HealthConnect')],
        sourceRecordId: 'xyz',
      ),
      isFalse,
    );
    expect(healthClientRequestId('abc'), 'hc:abc');
  });

  test('parses an authorized scale CSV and skips rows without a date', () {
    final rows = parseHealthCsv(
      'measuredAt,weightKg,bodyFatPct,source,deviceName,sourceRecordId\n'
      '2027-01-01T08:00:00Z,70.4,18.2,SmartScale,Scale A,row-1\n'
      ',71,19,SmartScale,Scale A,row-2\n',
    );
    expect(rows, hasLength(1));
    expect(rows.first.weightKg, 70.4);
    expect(rows.first.sourceRecordId, 'row-1');
  });

  test('body fat from a smart scale is not compared with a manual reading', () {
    expect(TransformationAnalytics.compositionComparable('Manual', 'SmartScale', 'bodyFat'), isFalse);
    expect(TransformationAnalytics.compositionComparable('HealthConnect', 'SmartScale', 'bodyFat'), isTrue);
    expect(TransformationAnalytics.compositionComparable('Manual', 'SmartScale', 'weight'), isTrue);

    final comparison = TransformationAnalytics.compare(
      TransformationAnalytics.series(
        [
          MeBodyMetricLog(id: 1, loggedAt: DateTime(2026, 11, 1), bodyFatPercent: 22, measurementSource: 'Manual'),
          MeBodyMetricLog(id: 2, loggedAt: DateTime(2026, 12, 1), bodyFatPercent: 20, measurementSource: 'SmartScale'),
        ],
        TrendMetric.bodyFat,
      ),
      '%',
      percentagePoints: true,
    );
    expect(comparison.note, contains('different source kinds'));
    expect(comparison.change, isNull);
    expect(comparison.changeLabel, 'Not compared');
  });
}
