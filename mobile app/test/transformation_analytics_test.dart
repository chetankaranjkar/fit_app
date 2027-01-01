import 'package:flutter_test/flutter_test.dart';
import 'package:pulsefit/features/progress/progress_insights.dart';
import 'package:pulsefit/features/progress/transformation_analytics.dart';
import 'package:pulsefit/models/me_models.dart';

MeBodyMetricLog _log({
  required int id,
  required DateTime at,
  num? weight,
  num? bodyFat,
  num? waist,
  num? leftBiceps,
  num? biceps,
  String? source,
  String? device,
}) {
  return MeBodyMetricLog(
    id: id,
    loggedAt: at,
    weight: weight,
    bodyFatPercent: bodyFat,
    waistCm: waist,
    leftBicepsCm: leftBiceps,
    bicepsCm: biceps,
    measurementSource: source,
    deviceName: device,
  );
}

void main() {
  test('missing values stay missing and are not treated as zero', () {
    expect(TransformationAnalytics.recorded(null), isNull);
    expect(TransformationAnalytics.recorded(0), isNull);
    expect(TransformationAnalytics.formatRecorded(null, 'kg'), 'Not recorded');
    expect(TransformationAnalytics.estimateBmi(72, null), isNull);
  });

  test('a change needs two recorded values', () {
    final comparison = TransformationAnalytics.compare(
      TransformationAnalytics.series(
        [_log(id: 1, at: DateTime(2026, 12, 1), weight: 80)],
        TrendMetric.weight,
      ),
      'kg',
    );
    expect(comparison.change, isNull);
    expect(comparison.changeLabel, 'Not compared');
  });

  test('body fat change uses percentage points', () {
    final comparison = TransformationAnalytics.compare(
      TransformationAnalytics.series(
        [
          _log(id: 1, at: DateTime(2026, 11, 1), bodyFat: 22),
          _log(id: 2, at: DateTime(2026, 12, 1), bodyFat: 20.5),
        ],
        TrendMetric.bodyFat,
      ),
      '%',
      percentagePoints: true,
    );
    expect(comparison.changeLabel, '-1.5 percentage points');
  });

  test('historical combined biceps are labelled and not copied into left or right', () {
    final reading = TransformationAnalytics.readPart(
      _log(id: 1, at: DateTime(2026, 10, 1), biceps: 34),
      BodyMapPart.biceps,
    );
    expect(reading.kind, 'historical-combined');
    expect(reading.label, contains('historical combined'));
    expect(reading.label, isNot(contains('Left')));
  });

  test('different sources are identified before a change is described', () {
    final comparison = TransformationAnalytics.compare(
      TransformationAnalytics.series(
        [
          _log(id: 1, at: DateTime(2026, 11, 1), waist: 84, source: 'Manual'),
          _log(id: 2, at: DateTime(2026, 12, 1), waist: 82, source: 'SmartScale', device: 'Scale A'),
        ],
        TrendMetric.waist,
      ),
      'cm',
    );
    expect(comparison.change, -2);
    expect(comparison.note, contains('Baseline source'));
    expect(comparison.note, contains('SmartScale'));
    expect(comparison.changeLabel, contains('-2.0'));
  });

  test('composition estimates from different source kinds stay identified', () {
    expect(TransformationAnalytics.compositionComparable('Manual', 'BodyCompositionAnalyzer', 'bodyFat'), isFalse);
    expect(TransformationAnalytics.sourceKind('HealthConnect'), 'consumer-estimate');
  });

  test('60 and 180 day windows start on the requested day', () {
    final now = DateTime(2026, 10, 12, 12);
    expect(ProgressInsights.rangeStart(ProgressDateRange.days60, now), DateTime(2026, 8, 13, 12));
    expect(ProgressInsights.rangeStart(ProgressDateRange.days180, now), DateTime(2026, 4, 15, 12));
  });
}
