import '../../models/me_models.dart';
import 'progress_insights.dart';

enum BodyMapPart {
  shoulders,
  chest,
  biceps,
  forearms,
  waist,
  hips,
  thighs,
  calves,
  neck,
}

enum TrendMetric { weight, bodyFat, muscleMass, waist, chest, shoulders, biceps, thighs, calves }

class RecordedPoint {
  const RecordedPoint({
    required this.loggedAt,
    required this.value,
    required this.kind,
    this.source,
    this.device,
  });

  final DateTime loggedAt;
  final double value;
  final String kind;
  final String? source;
  final String? device;
}

class MeasurementComparison {
  const MeasurementComparison({
    required this.baseline,
    required this.latest,
    required this.change,
    required this.changeLabel,
    required this.note,
    required this.baselineAt,
    required this.latestAt,
    required this.baselineSource,
    required this.latestSource,
  });

  final double? baseline;
  final double? latest;
  final double? change;
  final String changeLabel;
  final String? note;
  final DateTime? baselineAt;
  final DateTime? latestAt;
  final String? baselineSource;
  final String? latestSource;
}

class PartReading {
  const PartReading({
    required this.value,
    required this.kind,
    required this.label,
  });

  final double? value;
  final String kind;
  final String label;
}

class TransformationAnalytics {
  TransformationAnalytics._();

  static const bodyParts = <BodyMapPart, String>{
    BodyMapPart.shoulders: 'Shoulders',
    BodyMapPart.chest: 'Chest',
    BodyMapPart.biceps: 'Biceps',
    BodyMapPart.forearms: 'Forearms',
    BodyMapPart.waist: 'Waist',
    BodyMapPart.hips: 'Hips',
    BodyMapPart.thighs: 'Thighs',
    BodyMapPart.calves: 'Calves',
    BodyMapPart.neck: 'Neck',
  };

  static const trendMetrics = <TrendMetric, ({String label, String unit})>{
    TrendMetric.weight: (label: 'Weight', unit: 'kg'),
    TrendMetric.bodyFat: (label: 'Body fat', unit: '%'),
    TrendMetric.muscleMass: (label: 'Muscle mass', unit: 'kg'),
    TrendMetric.waist: (label: 'Waist', unit: 'cm'),
    TrendMetric.chest: (label: 'Chest', unit: 'cm'),
    TrendMetric.shoulders: (label: 'Shoulders', unit: 'cm'),
    TrendMetric.biceps: (label: 'Biceps', unit: 'cm'),
    TrendMetric.thighs: (label: 'Thighs', unit: 'cm'),
    TrendMetric.calves: (label: 'Calves', unit: 'cm'),
  };

  static double? recorded(num? value) {
    if (value == null) return null;
    final number = value.toDouble();
    if (!number.isFinite || number <= 0) return null;
    return number;
  }

  static String formatRecorded(num? value, String unit) {
    final number = recorded(value);
    if (number == null) return 'Not recorded';
    final shown = number == number.roundToDouble() ? number.toStringAsFixed(0) : number.toStringAsFixed(1);
    return '$shown $unit';
  }

  static String sourceLabel(String? source, String? device) {
    final parts = [source?.trim(), device?.trim()].whereType<String>().where((part) => part.isNotEmpty);
    return parts.isEmpty ? 'Source not recorded' : parts.join(' · ');
  }

  static String sourceKind(String? source) {
    final value = (source ?? 'Manual').trim();
    if (value == 'BodyCompositionAnalyzer') return 'professional-estimate';
    if (value == 'SmartScale' || value == 'HealthConnect') return 'consumer-estimate';
    if (value == 'TrainerAssessment') return 'trainer-assessment';
    return 'manual-tape';
  }

  static bool compositionComparable(String? earlier, String? later, String kind) {
    if (kind != 'bodyFat' && kind != 'muscleMass' && kind != 'fatFreeMass') return true;
    return sourceKind(earlier) == sourceKind(later);
  }

  static double? estimateBmi(num? weightKg, num? heightCm) {
    final weight = recorded(weightKg);
    final height = recorded(heightCm);
    if (weight == null || height == null) return null;
    final meters = height / 100;
    if (meters <= 0) return null;
    return weight / (meters * meters);
  }

  static List<MeBodyMetricLog> chronological(Iterable<MeBodyMetricLog> rows) {
    final list = rows.toList()
      ..sort((a, b) {
        final delta = a.loggedAt.compareTo(b.loggedAt);
        return delta != 0 ? delta : a.id.compareTo(b.id);
      });
    return list;
  }

  static List<MeBodyMetricLog> inWindow(
    Iterable<MeBodyMetricLog> rows,
    ProgressDateRange range,
    DateTime now, {
    DateTime? customFrom,
    DateTime? customTo,
  }) {
    return ProgressInsights.filterDated(
      rows,
      (row) => row.loggedAt,
      range,
      now,
      customFrom: customFrom,
      customTo: customTo,
    );
  }

  static PartReading readPart(MeBodyMetricLog row, BodyMapPart part) {
    switch (part) {
      case BodyMapPart.shoulders:
        return _single(row.shouldersCm);
      case BodyMapPart.chest:
        return _single(row.chestCm);
      case BodyMapPart.waist:
        return _single(row.waistCm);
      case BodyMapPart.hips:
        return _single(row.hipsCm);
      case BodyMapPart.neck:
        return _single(row.neckCm);
      case BodyMapPart.biceps:
        return _limb(row.leftBicepsCm, row.rightBicepsCm, row.bicepsCm);
      case BodyMapPart.forearms:
        return _limb(row.leftForearmCm, row.rightForearmCm, row.forearmsCm);
      case BodyMapPart.thighs:
        return _limb(row.leftThighCm, row.rightThighCm, row.thighsCm);
      case BodyMapPart.calves:
        return _limb(row.leftCalfCm, row.rightCalfCm, row.calvesCm);
    }
  }

  static PartReading _single(num? value) {
    final number = recorded(value);
    return PartReading(
      value: number,
      kind: number == null ? 'missing' : 'single',
      label: number == null ? 'Not recorded' : formatRecorded(number, 'cm'),
    );
  }

  static PartReading _limb(num? left, num? right, num? combined) {
    final leftValue = recorded(left);
    final rightValue = recorded(right);
    if (leftValue != null || rightValue != null) {
      return PartReading(
        value: leftValue ?? rightValue,
        kind: 'left-right',
        label:
            '${leftValue == null ? 'Left not recorded' : 'Left ${formatRecorded(leftValue, 'cm')}'} · ${rightValue == null ? 'Right not recorded' : 'Right ${formatRecorded(rightValue, 'cm')}'}',
      );
    }
    final combinedValue = recorded(combined);
    if (combinedValue != null) {
      return PartReading(
        value: combinedValue,
        kind: 'historical-combined',
        label: '${formatRecorded(combinedValue, 'cm')} · historical combined measurement',
      );
    }
    return const PartReading(value: null, kind: 'missing', label: 'Not recorded');
  }

  static ({double? value, String kind}) trendValue(MeBodyMetricLog row, TrendMetric metric) {
    switch (metric) {
      case TrendMetric.weight:
        return (value: recorded(row.weight), kind: 'weight');
      case TrendMetric.bodyFat:
        return (value: recorded(row.bodyFatPercent), kind: 'bodyFat');
      case TrendMetric.muscleMass:
        return (value: recorded(row.muscleMass), kind: 'muscleMass');
      case TrendMetric.waist:
        return (value: recorded(row.waistCm), kind: 'waist');
      case TrendMetric.chest:
        return (value: recorded(row.chestCm), kind: 'chest');
      case TrendMetric.shoulders:
        return (value: recorded(row.shouldersCm), kind: 'shoulders');
      case TrendMetric.biceps:
        final reading = readPart(row, BodyMapPart.biceps);
        return (value: reading.value, kind: reading.kind);
      case TrendMetric.thighs:
        final reading = readPart(row, BodyMapPart.thighs);
        return (value: reading.value, kind: reading.kind);
      case TrendMetric.calves:
        final reading = readPart(row, BodyMapPart.calves);
        return (value: reading.value, kind: reading.kind);
    }
  }

  static List<RecordedPoint> series(Iterable<MeBodyMetricLog> rows, TrendMetric metric) {
    return chronological(rows).expand((row) {
      final reading = trendValue(row, metric);
      if (reading.value == null) return const <RecordedPoint>[];
      return [
        RecordedPoint(
          loggedAt: row.loggedAt,
          value: reading.value!,
          kind: reading.kind,
          source: row.measurementSource,
          device: row.deviceName,
        ),
      ];
    }).toList();
  }

  static List<RecordedPoint> partSeries(Iterable<MeBodyMetricLog> rows, BodyMapPart part) {
    return chronological(rows).expand((row) {
      final reading = readPart(row, part);
      if (reading.value == null) return const <RecordedPoint>[];
      return [
        RecordedPoint(
          loggedAt: row.loggedAt,
          value: reading.value!,
          kind: reading.kind,
          source: row.measurementSource,
          device: row.deviceName,
        ),
      ];
    }).toList();
  }

  static MeasurementComparison compare(
    List<RecordedPoint> points,
    String unit, {
    bool percentagePoints = false,
  }) {
    if (points.length < 2) {
      final only = points.isEmpty ? null : points.first;
      return MeasurementComparison(
        baseline: only?.value,
        latest: only?.value,
        change: null,
        changeLabel: 'Not compared',
        note: points.isEmpty
            ? 'No recorded values in this window.'
            : 'A second recorded value is needed before a change can be calculated.',
        baselineAt: only?.loggedAt,
        latestAt: only?.loggedAt,
        baselineSource: only == null ? null : sourceLabel(only.source, only.device),
        latestSource: only == null ? null : sourceLabel(only.source, only.device),
      );
    }

    final baseline = points.first;
    final latest = points.last;
    final notes = <String>[];
    if (baseline.kind != latest.kind) {
      notes.add('These readings use different measurement types, so the change is shown with that difference identified.');
    }
    if (!compositionComparable(baseline.source, latest.source, baseline.kind)) {
      notes.add('These composition readings come from different source kinds, so they are not treated as the same measurement.');
    }
    final baselineSource = sourceLabel(baseline.source, baseline.device);
    final latestSource = sourceLabel(latest.source, latest.device);
    if (baselineSource != latestSource) {
      notes.add('Baseline source: $baselineSource. Latest source: $latestSource.');
    }
    final incompatible = notes.any((note) => note.contains('different measurement types') || note.contains('different source kinds'));
    final change = incompatible ? null : latest.value - baseline.value;
    final sign = (change ?? 0) > 0 ? '+' : '';
    return MeasurementComparison(
      baseline: baseline.value,
      latest: latest.value,
      change: change,
      changeLabel: change == null
          ? 'Not compared'
          : percentagePoints
              ? '$sign${change.toStringAsFixed(1)} percentage points'
              : '$sign${change.toStringAsFixed(1)} $unit',
      note: notes.isEmpty ? null : notes.join(' '),
      baselineAt: baseline.loggedAt,
      latestAt: latest.loggedAt,
      baselineSource: baselineSource,
      latestSource: latestSource,
    );
  }

  static MeBodyMetricLog? latest(Iterable<MeBodyMetricLog> rows) {
    final ordered = chronological(rows);
    return ordered.isEmpty ? null : ordered.last;
  }

  static double? latestHeight(Iterable<MeBodyMetricLog> rows, num? profileHeight) {
    for (final row in chronological(rows).reversed) {
      final height = recorded(row.height);
      if (height != null) return height;
    }
    return recorded(profileHeight);
  }
}
