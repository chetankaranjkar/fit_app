import 'dart:io';

import 'package:health/health.dart';
import 'package:permission_handler/permission_handler.dart';

import 'phone_health_snapshot.dart';

abstract class PhoneHealthSource {
  Future<bool> isAvailable();

  Future<void> promptInstall();

  Future<bool> hasReadAccess();

  Future<bool> requestReadAccess();

  /// Extra types used by the Google Fit screen. Defaults to the core grant.
  Future<bool> hasExtendedAccess() => hasReadAccess();

  Future<bool> requestExtendedAccess() => requestReadAccess();

  Future<void> revokeAccess() async {}

  /// [vitalsFrom] and [vitalsTo] limit heart rate, oxygen, and active calories.
  /// The Google Fit screen omits them and reads the last 30 days.
  Future<PhoneHealthSnapshot> read({
    required DateTime now,
    DateTime? vitalsFrom,
    DateTime? vitalsTo,
  });
}

class HealthConnectSource implements PhoneHealthSource {
  HealthConnectSource({Health? health}) : _health = health ?? Health();

  final Health _health;
  var _configured = false;

  /// Core types already used by the Google Fit screen and workout band card.
  static const readTypes = <HealthDataType>[
    HealthDataType.STEPS,
    HealthDataType.WEIGHT,
    HealthDataType.WORKOUT,
    HealthDataType.HEART_RATE,
    HealthDataType.BLOOD_OXYGEN,
    HealthDataType.ACTIVE_ENERGY_BURNED,
  ];

  /// Additional Health Connect types. Requested only from the Google Fit screen.
  static const extendedTypes = <HealthDataType>[
    HealthDataType.BODY_FAT_PERCENTAGE,
    HealthDataType.LEAN_BODY_MASS,
    HealthDataType.DISTANCE_DELTA,
    HealthDataType.SLEEP_ASLEEP,
  ];

  static const readAccess = <HealthDataAccess>[
    HealthDataAccess.READ,
    HealthDataAccess.READ,
    HealthDataAccess.READ,
    HealthDataAccess.READ,
    HealthDataAccess.READ,
    HealthDataAccess.READ,
  ];

  static List<HealthDataAccess> _reads(int count) =>
      List<HealthDataAccess>.filled(count, HealthDataAccess.READ);

  Future<void> _ensureConfigured() async {
    if (_configured) return;
    await _health.configure();
    _configured = true;
  }

  @override
  Future<bool> isAvailable() async {
    await _ensureConfigured();
    return _health.isHealthConnectAvailable();
  }

  @override
  Future<void> promptInstall() => _health.installHealthConnect();

  @override
  Future<bool> hasReadAccess() async {
    await _ensureConfigured();
    final granted = await _health.hasPermissions(readTypes, permissions: readAccess);
    return granted == true;
  }

  @override
  Future<bool> requestReadAccess() async {
    await _ensureConfigured();
    if (Platform.isAndroid) {
      await Permission.activityRecognition.request();
    }
    return _health.requestAuthorization(readTypes, permissions: readAccess);
  }

  @override
  Future<bool> hasExtendedAccess() async {
    await _ensureConfigured();
    final granted = await _health.hasPermissions(extendedTypes, permissions: _reads(extendedTypes.length));
    return granted == true;
  }

  @override
  Future<bool> requestExtendedAccess() async {
    await _ensureConfigured();
    final core = await requestReadAccess();
    if (!core) return false;
    return _health.requestAuthorization(extendedTypes, permissions: _reads(extendedTypes.length));
  }

  @override
  Future<void> revokeAccess() async {
    await _ensureConfigured();
    await _health.revokePermissions();
  }

  @override
  Future<PhoneHealthSnapshot> read({
    required DateTime now,
    DateTime? vitalsFrom,
    DateTime? vitalsTo,
  }) async {
    await _ensureConfigured();
    final local = now.toLocal();
    final todayStart = DateTime(local.year, local.month, local.day);
    final windowed = vitalsFrom != null && vitalsTo != null;
    final steps = <DailyStepCount>[];
    if (!windowed) {
      for (var offset = 6; offset >= 0; offset--) {
        final start = todayStart.subtract(Duration(days: offset));
        final end = offset == 0 ? local : start.add(const Duration(days: 1));
        final count = await _health.getTotalStepsInInterval(start, end);
        steps.add(DailyStepCount(day: start, count: count));
      }
    }

    final start = windowed ? vitalsFrom : todayStart.subtract(const Duration(days: 30));
    final end = windowed ? vitalsTo : local;
    final points = await _readTypes(
      types: [
        if (!windowed) HealthDataType.WEIGHT,
        if (!windowed) HealthDataType.WORKOUT,
        HealthDataType.HEART_RATE,
        HealthDataType.BLOOD_OXYGEN,
        HealthDataType.ACTIVE_ENERGY_BURNED,
      ],
      startTime: start,
      endTime: end,
    );
    final extended = windowed
        ? const <HealthDataPoint>[]
        : await _readTypes(
            types: extendedTypes,
            startTime: start,
            endTime: end,
          );

    final weights = <PhoneWeightReading>[];
    final bodyFat = <PhoneBodyFatReading>[];
    final leanMass = <PhoneLeanMassReading>[];
    final distances = <PhoneDistanceSample>[];
    final sleep = <PhoneSleepReading>[];
    final workouts = <PhoneWorkoutReading>[];
    final heartRates = <PhoneHeartRateReading>[];
    final bloodOxygen = <PhoneBloodOxygenReading>[];
    final calories = <PhoneCalorieSample>[];
    for (final point in [...points, ...extended]) {
      if (point.type == HealthDataType.WEIGHT && point.value is NumericHealthValue) {
        final numeric = (point.value as NumericHealthValue).numericValue;
        final kg = weightKilograms(numericValue: numeric, unit: point.unit);
        if (kg == null) continue;
        weights.add(PhoneWeightReading(
          kilograms: kg,
          recordedAt: point.dateFrom,
          sourceRecordId: _recordId(point),
          deviceName: _deviceName(point),
          originalUnit: point.unit.name,
          originalValue: numeric.toDouble(),
        ));
      } else if (point.type == HealthDataType.BODY_FAT_PERCENTAGE && point.value is NumericHealthValue) {
        final percent = bodyFatPercent((point.value as NumericHealthValue).numericValue);
        if (percent == null) continue;
        bodyFat.add(PhoneBodyFatReading(
          percent: percent,
          recordedAt: point.dateFrom,
          sourceRecordId: _recordId(point),
          deviceName: _deviceName(point),
        ));
      } else if (point.type == HealthDataType.LEAN_BODY_MASS && point.value is NumericHealthValue) {
        final numeric = (point.value as NumericHealthValue).numericValue;
        final kg = weightKilograms(numericValue: numeric, unit: point.unit);
        if (kg == null) continue;
        leanMass.add(PhoneLeanMassReading(
          kilograms: kg,
          recordedAt: point.dateFrom,
          sourceRecordId: _recordId(point),
          deviceName: _deviceName(point),
          originalUnit: point.unit.name,
        ));
      } else if (point.type == HealthDataType.DISTANCE_DELTA && point.value is NumericHealthValue) {
        final meters = distanceMeters(
          numericValue: (point.value as NumericHealthValue).numericValue,
          unit: point.unit,
        );
        if (meters == null) continue;
        distances.add(PhoneDistanceSample(meters: meters, start: point.dateFrom, end: point.dateTo));
      } else if (point.type == HealthDataType.SLEEP_ASLEEP && point.value is NumericHealthValue) {
        final minutes = (point.value as NumericHealthValue).numericValue.toDouble();
        if (minutes <= 0) continue;
        sleep.add(PhoneSleepReading(minutes: minutes, start: point.dateFrom, end: point.dateTo));
      } else if (point.type == HealthDataType.WORKOUT && point.value is WorkoutHealthValue) {
        final workout = point.value as WorkoutHealthValue;
        workouts.add(
          PhoneWorkoutReading(
            activity: workoutActivityLabel(workout.workoutActivityType.name),
            start: point.dateFrom,
            end: point.dateTo,
            energyKcal: workout.totalEnergyBurned,
            sourceRecordId: _recordId(point),
            deviceName: _deviceName(point),
          ),
        );
      } else if (point.type == HealthDataType.HEART_RATE && point.value is NumericHealthValue) {
        final bpm = heartRateBpm((point.value as NumericHealthValue).numericValue);
        if (bpm == null) continue;
        heartRates.add(PhoneHeartRateReading(bpm: bpm, recordedAt: point.dateFrom));
      } else if (point.type == HealthDataType.BLOOD_OXYGEN && point.value is NumericHealthValue) {
        final percent = bloodOxygenPercent((point.value as NumericHealthValue).numericValue);
        if (percent == null) continue;
        bloodOxygen.add(PhoneBloodOxygenReading(percent: percent, recordedAt: point.dateFrom));
      } else if (point.type == HealthDataType.ACTIVE_ENERGY_BURNED && point.value is NumericHealthValue) {
        final kcal = (point.value as NumericHealthValue).numericValue.toDouble();
        if (kcal <= 0) continue;
        calories.add(PhoneCalorieSample(kilocalories: kcal, start: point.dateFrom, end: point.dateTo));
      }
    }

    return snapshotFromReadings(
      steps: steps,
      weights: weights,
      workouts: workouts,
      heartRates: heartRates,
      bloodOxygen: bloodOxygen,
      calories: calories,
      bodyFat: bodyFat,
      leanMass: leanMass,
      distances: distances,
      sleep: sleep,
      heartRateLimit: windowed ? 800 : 24,
    );
  }

  Future<List<HealthDataPoint>> _readTypes({
    required List<HealthDataType> types,
    required DateTime startTime,
    required DateTime endTime,
  }) async {
    if (types.isEmpty) return const [];
    try {
      return await _health.getHealthDataFromTypes(
        types: types,
        startTime: startTime,
        endTime: endTime,
      );
    } catch (_) {
      return const [];
    }
  }

  String? _recordId(HealthDataPoint point) {
    final uuid = point.uuid.trim();
    return uuid.isEmpty ? null : uuid;
  }

  String? _deviceName(HealthDataPoint point) {
    final name = point.sourceName.trim();
    return name.isEmpty ? null : name;
  }
}
