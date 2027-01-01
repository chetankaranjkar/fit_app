import 'dart:convert';

import 'package:file_picker/file_picker.dart';
import 'package:flutter/cupertino.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../core/api_exception.dart';
import '../../providers/me_providers.dart';
import '../../services/me_service.dart';
import '../../theme/app_colors.dart';
import '../../theme/app_theme.dart';
import '../../theme/app_typography.dart';
import '../../widgets/app_button.dart';
import '../../widgets/empty_state.dart';
import '../../widgets/glass_card.dart';
import '../../widgets/premium_background.dart';
import '../../widgets/section_header.dart';
import 'health_csv_import.dart';
import 'health_measurement_import.dart';
import 'health_sync_store.dart';
import 'phone_health_provider.dart';
import 'phone_health_snapshot.dart';

class PhoneHealthScreen extends ConsumerStatefulWidget {
  const PhoneHealthScreen({super.key});

  @override
  ConsumerState<PhoneHealthScreen> createState() => _PhoneHealthScreenState();
}

enum _HealthPhase { checking, unavailable, consent, loading, ready, failed }

class _PhoneHealthScreenState extends ConsumerState<PhoneHealthScreen> {
  _HealthPhase _phase = _HealthPhase.checking;
  PhoneHealthSnapshot? _snapshot;
  String? _message;
  bool _savingWeight = false;
  bool _importing = false;
  String? _syncStatus;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _bootstrap());
  }

  Future<void> _bootstrap() async {
    final source = ref.read(phoneHealthSourceProvider);
    try {
      final available = await source.isAvailable();
      if (!mounted) return;
      if (!available) {
        setState(() => _phase = _HealthPhase.unavailable);
        return;
      }
      final granted = await source.hasReadAccess();
      if (!mounted) return;
      if (!granted) {
        setState(() => _phase = _HealthPhase.consent);
        return;
      }
      await _load();
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _phase = _HealthPhase.failed;
        _message = error.toString();
      });
    }
  }

  Future<void> _connect() async {
    setState(() {
      _phase = _HealthPhase.loading;
      _message = null;
    });
    final source = ref.read(phoneHealthSourceProvider);
    try {
      final granted = await source.requestReadAccess();
      if (!mounted) return;
      if (!granted) {
        setState(() {
          _phase = _HealthPhase.consent;
          _message =
              'Health Connect did not grant read access. Allow steps, weight, exercise, heart rate, blood oxygen, and calories, then try again.';
        });
        return;
      }
      await source.requestExtendedAccess();
      await _load();
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _phase = _HealthPhase.failed;
        _message = error.toString();
      });
    }
  }

  Future<void> _load() async {
    setState(() => _phase = _HealthPhase.loading);
    final source = ref.read(phoneHealthSourceProvider);
    try {
      final snapshot = await source.read(now: DateTime.now());
      await HealthMeasurementImport().retryQueued();
      final pending = await HealthSyncStore.instance.pending();
      final lastSync = await HealthSyncStore.instance.lastSyncedAt();
      if (!mounted) return;
      setState(() {
        _snapshot = snapshot;
        _phase = _HealthPhase.ready;
        _message = null;
        _syncStatus = pending.isNotEmpty
            ? '${pending.length} measurement(s) waiting to sync.'
            : lastSync == null
                ? 'Health Connect readings stay on this phone until you save them.'
                : 'Last measurement sync ${DateFormat('MMM d, h:mm a').format(lastSync.toLocal())}.';
      });
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _phase = _HealthPhase.failed;
        _message = error.toString();
      });
    }
  }

  Future<void> _saveLatestWeight() async {
    final latest = _snapshot?.latestWeight;
    if (latest == null || _savingWeight) return;
    setState(() => _savingWeight = true);
    try {
      await MeService.instance.createBodyMetric(
        weightKg: latest.kilograms,
        notes: 'From Health Connect',
        measurementDate: latest.recordedAt,
        measurementSource: 'HealthConnect',
        clientRequestId: latest.sourceRecordId == null ? null : healthClientRequestId(latest.sourceRecordId!),
        fields: {
          if (latest.deviceName != null) 'deviceName': latest.deviceName,
          if (latest.sourceRecordId != null) 'sourceRecordId': latest.sourceRecordId,
          'originalUnit': latest.originalUnit ?? 'KILOGRAM',
          'measurementType': 'Weight',
        },
      );
      ref.invalidate(bodyMetricsProvider);
      if (!mounted) return;
      setState(() => _savingWeight = false);
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _savingWeight = false;
        _message = error is ApiException ? error.message : error.toString();
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final recorded = ref.watch(bodyMetricsProvider).asData?.value ?? const [];
    final latest = _snapshot?.latestWeight;
    final alreadySaved = latest != null &&
        weightAlreadyRecorded(
          recorded: recorded.map((row) => (at: row.loggedAt, weight: row.weight)),
          at: latest.recordedAt,
          kilograms: latest.kilograms,
        );

    return CupertinoPageScaffold(
      backgroundColor: AppColors.resolveBg(context),
      navigationBar: CupertinoNavigationBar(
        middle: const Text('Google Fit'),
        leading: CupertinoNavigationBarBackButton(onPressed: () => context.pop()),
      ),
      child: Stack(
        children: [
          const Positioned.fill(child: PremiumBackground()),
          SafeArea(
            child: ListView(
              padding: const EdgeInsets.all(AppSpacing.lg),
              children: [
                Text(
                  'Steps, distance, weight, body fat, sleep, and workouts stay on this phone while they are only in Health Connect. Saving a weigh-in sends that measurement to Tiger Fitness. Heart rate, oxygen, and calories appear only when a connected app writes them. Gym check-ins and assigned sessions stay separate. This screen does not diagnose or recommend treatment.',
                  style: AppType.subhead.copyWith(color: AppColors.resolveTextSecondary(context), height: 1.35),
                ),
                const SizedBox(height: AppSpacing.lg),
                ..._body(context, alreadySaved: alreadySaved),
              ],
            ),
          ),
        ],
      ),
    );
  }

  List<Widget> _body(BuildContext context, {required bool alreadySaved}) {
    switch (_phase) {
      case _HealthPhase.checking:
      case _HealthPhase.loading:
        return const [
          SizedBox(height: 48),
          Center(child: CupertinoActivityIndicator()),
        ];
      case _HealthPhase.unavailable:
        return [
          const EmptyState(
            title: 'Health Connect is not available',
            message:
                'Install Health Connect, then allow Google Fit (and Fitbit Air, if you use one) to write health data into it.',
          ),
          const SizedBox(height: AppSpacing.md),
          AppButton(
            label: 'Install Health Connect',
            onTap: () => ref.read(phoneHealthSourceProvider).promptInstall(),
          ),
        ];
      case _HealthPhase.consent:
        return [
          if (_message != null) ...[
            Text(_message!, style: AppType.caption.copyWith(color: AppColors.danger)),
            const SizedBox(height: AppSpacing.md),
          ],
          const EmptyState(
            title: 'Connect Google Fit',
            message:
                'PulseFit reads steps, weight, exercise, heart rate, oxygen, and active calories first. Body fat, lean mass, distance, and sleep are requested next. It does not write workouts back to Google Fit.',
          ),
          const SizedBox(height: AppSpacing.md),
          AppButton(label: 'Allow health data', onTap: _connect),
        ];
      case _HealthPhase.failed:
        return [
          ErrorStateView(
            message: _message ?? 'Health data could not be read.',
            onRetry: _bootstrap,
          ),
        ];
      case _HealthPhase.ready:
        final snapshot = _snapshot;
        if (snapshot == null) {
          return [
            ErrorStateView(message: 'Health data could not be read.', onRetry: _load),
          ];
        }
        return [
          _StepsCard(steps: snapshot.steps, today: snapshot.stepsToday),
          const SizedBox(height: AppSpacing.md),
          _ActivitySummaryCard(snapshot: snapshot),
          if (_syncStatus != null) ...[
            const SizedBox(height: AppSpacing.sm),
            Text(_syncStatus!, style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
          ],
          const SizedBox(height: AppSpacing.xl),
          const SectionHeader(title: 'Heart rate'),
          const SizedBox(height: AppSpacing.md),
          if (snapshot.heartRates.isEmpty)
            const EmptyState(
              title: 'No heart rate from the band',
              message:
                  'Sync the Fitbit in its app, then in Health Connect allow Fitbit to write heart rate and allow Tiger Fitness to read it.',
            )
          else
            _HeartRateCard(readings: snapshot.heartRates),
          if (snapshot.bloodOxygen.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.xl),
            const SectionHeader(title: 'Oxygen level'),
            const SizedBox(height: AppSpacing.md),
            _BloodOxygenCard(readings: snapshot.bloodOxygen),
          ],
          if (snapshot.bodyFat.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.xl),
            const SectionHeader(title: 'Body fat'),
            const SizedBox(height: AppSpacing.md),
            _BodyFatCard(readings: snapshot.bodyFat),
          ],
          if (snapshot.sleep.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.xl),
            const SectionHeader(title: 'Sleep'),
            const SizedBox(height: AppSpacing.md),
            _SleepCard(readings: snapshot.sleep),
          ],
          const SizedBox(height: AppSpacing.xl),
          const SectionHeader(title: 'Weight'),
          const SizedBox(height: AppSpacing.md),
          _WeightCard(
            weights: snapshot.weights,
            alreadySaved: alreadySaved,
            saving: _savingWeight,
            onSave: _saveLatestWeight,
          ),
          if (_message != null) ...[
            const SizedBox(height: AppSpacing.sm),
            Text(_message!, style: AppType.caption.copyWith(color: AppColors.danger)),
          ],
          const SizedBox(height: AppSpacing.xl),
          const SectionHeader(title: 'Workouts'),
          const SizedBox(height: AppSpacing.md),
          _WorkoutCard(workouts: snapshot.workouts),
          const SizedBox(height: AppSpacing.xl),
          const SectionHeader(title: 'Save measurements'),
          const SizedBox(height: AppSpacing.md),
          AppButton(
            label: 'Import Health Connect weigh-ins',
            isLoading: _importing,
            onTap: _importing ? null : _importHealthConnect,
          ),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: 'Import CSV export',
            style: AppButtonStyle.secondary,
            onTap: _importing ? null : _importCsv,
          ),
          const SizedBox(height: AppSpacing.xl),
          const SectionHeader(title: 'Permissions'),
          const SizedBox(height: AppSpacing.md),
          Text(
            'You can review or revoke Health Connect access in Android settings. Revoking stops new reads. Measurements already saved to Tiger Fitness stay in your recorded history until you delete them.',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context), height: 1.35),
          ),
          const SizedBox(height: AppSpacing.sm),
          AppButton(
            label: 'Revoke Health Connect access',
            style: AppButtonStyle.secondary,
            onTap: _revoke,
          ),
        ];
    }
  }

  Future<void> _importHealthConnect() async {
    final snapshot = _snapshot;
    if (snapshot == null || _importing) return;
    setState(() => _importing = true);
    try {
      final recorded = ref.read(bodyMetricsProvider).asData?.value ?? const [];
      final result = await HealthMeasurementImport().importSnapshot(
        snapshot: snapshot,
        recorded: recorded.map(
          (row) => (
            sourceRecordId: row.sourceRecordId,
            source: row.measurementSource,
            at: row.loggedAt,
            weight: row.weight,
          ),
        ),
      );
      ref.invalidate(bodyMetricsProvider);
      if (!mounted) return;
      setState(() {
        _importing = false;
        _syncStatus = result.queued > 0
            ? '${result.queued} measurement(s) queued until the phone is online.'
            : 'Imported ${result.imported}. Skipped ${result.skipped} already saved.';
        _message = result.message;
      });
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _importing = false;
        _message = error is ApiException ? error.message : error.toString();
      });
    }
  }

  Future<void> _importCsv() async {
    final picked = await FilePicker.platform.pickFiles(withData: true, type: FileType.custom, allowedExtensions: ['csv']);
    final bytes = picked?.files.single.bytes;
    if (bytes == null) return;
    setState(() => _importing = true);
    try {
      final rows = parseHealthCsv(utf8.decode(bytes));
      var imported = 0;
      for (final row in rows) {
        if (row.weightKg == null && row.bodyFatPct == null && row.fatFreeMassKg == null && row.muscleMassKg == null) {
          continue;
        }
        await MeService.instance.createBodyMetric(
          weightKg: row.weightKg,
          bodyFatPct: row.bodyFatPct,
          measurementDate: row.measuredAt,
          measurementSource: row.source,
          clientRequestId: row.sourceRecordId == null ? null : healthClientRequestId(row.sourceRecordId!),
          notes: 'Imported from an authorized CSV export.',
          fields: {
            if (row.fatFreeMassKg != null) 'fatFreeMassKg': row.fatFreeMassKg,
            if (row.muscleMassKg != null) 'muscleMassKg': row.muscleMassKg,
            if (row.deviceName != null) 'deviceName': row.deviceName,
            if (row.originalUnit != null) 'originalUnit': row.originalUnit,
            if (row.sourceRecordId != null) 'sourceRecordId': row.sourceRecordId,
            'measurementType': 'Composition',
          },
        );
        imported++;
      }
      ref.invalidate(bodyMetricsProvider);
      if (!mounted) return;
      setState(() {
        _importing = false;
        _syncStatus = 'Imported $imported CSV row(s). Duplicate source ids reuse the existing record.';
      });
    } catch (error) {
      if (!mounted) return;
      setState(() {
        _importing = false;
        _message = error is ApiException ? error.message : error.toString();
      });
    }
  }

  Future<void> _revoke() async {
    await ref.read(phoneHealthSourceProvider).revokeAccess();
    if (!mounted) return;
    setState(() {
      _phase = _HealthPhase.consent;
      _snapshot = null;
      _message = 'Health Connect access was revoked on this phone.';
    });
  }
}

class _StepsCard extends StatelessWidget {
  const _StepsCard({required this.steps, required this.today});

  final List<DailyStepCount> steps;
  final int? today;

  @override
  Widget build(BuildContext context) {
    final dayFormat = DateFormat('E');
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Steps today', style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
          const SizedBox(height: 4),
          Text(
            today == null ? '—' : today.toString(),
            style: AppType.largeTitle.copyWith(color: AppColors.resolveText(context)),
          ),
          const SizedBox(height: AppSpacing.md),
          Row(
            children: [
              for (final day in steps)
                Expanded(
                  child: Column(
                    children: [
                      Text(
                        day.count == null ? '—' : day.count.toString(),
                        style: AppType.caption.copyWith(color: AppColors.resolveText(context)),
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 4),
                      Text(
                        dayFormat.format(day.day),
                        style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
                      ),
                    ],
                  ),
                ),
            ],
          ),
        ],
      ),
    );
  }
}

class _HeartRateCard extends StatelessWidget {
  const _HeartRateCard({required this.readings});

  final List<PhoneHeartRateReading> readings;

  @override
  Widget build(BuildContext context) {
    final latest = readings.first;
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Latest', style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
          const SizedBox(height: 4),
          Text(
            '${latest.bpm} bpm',
            style: AppType.largeTitle.copyWith(color: AppColors.resolveText(context)),
          ),
          const SizedBox(height: 4),
          Text(
            DateFormat('MMM d, h:mm a').format(latest.recordedAt.toLocal()),
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          const SizedBox(height: AppSpacing.md),
          for (final row in readings.take(6))
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  Expanded(
                    child: Text(
                      DateFormat('MMM d, h:mm a').format(row.recordedAt.toLocal()),
                      style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                    ),
                  ),
                  Text(
                    '${row.bpm} bpm',
                    style: AppType.subhead.copyWith(color: AppColors.resolveTextSecondary(context)),
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

class _BloodOxygenCard extends StatelessWidget {
  const _BloodOxygenCard({required this.readings});

  final List<PhoneBloodOxygenReading> readings;

  @override
  Widget build(BuildContext context) {
    final latest = readings.first;
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Latest SpO₂', style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
          const SizedBox(height: 4),
          Text(
            '${latest.percent.round()}%',
            style: AppType.largeTitle.copyWith(color: AppColors.resolveText(context)),
          ),
          const SizedBox(height: 4),
          Text(
            DateFormat('MMM d, h:mm a').format(latest.recordedAt.toLocal()),
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          const SizedBox(height: AppSpacing.md),
          for (final row in readings.take(6))
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  Expanded(
                    child: Text(
                      DateFormat('MMM d, h:mm a').format(row.recordedAt.toLocal()),
                      style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                    ),
                  ),
                  Text(
                    '${row.percent.round()}%',
                    style: AppType.subhead.copyWith(color: AppColors.resolveTextSecondary(context)),
                  ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

class _WeightCard extends StatelessWidget {
  const _WeightCard({
    required this.weights,
    required this.alreadySaved,
    required this.saving,
    required this.onSave,
  });

  final List<PhoneWeightReading> weights;
  final bool alreadySaved;
  final bool saving;
  final VoidCallback onSave;

  @override
  Widget build(BuildContext context) {
    if (weights.isEmpty) {
      return const EmptyState(
        title: 'No weight in Health Connect',
        message: 'Weigh-ins from Google Fit appear here after Health Connect has a weight record from the last 30 days.',
      );
    }
    final latest = weights.first;
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '${latest.kilograms.toStringAsFixed(1)} kg',
            style: AppType.title2.copyWith(color: AppColors.resolveText(context)),
          ),
          const SizedBox(height: 4),
          Text(
            'Latest ${DateFormat('MMM d, h:mm a').format(latest.recordedAt.toLocal())}',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          const SizedBox(height: AppSpacing.md),
          for (final row in weights.take(6))
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                children: [
                  Expanded(
                    child: Text(
                      DateFormat('MMM d').format(row.recordedAt.toLocal()),
                      style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                    ),
                  ),
                  Text(
                    '${row.kilograms.toStringAsFixed(1)} kg',
                    style: AppType.subhead.copyWith(color: AppColors.resolveTextSecondary(context)),
                  ),
                ],
              ),
            ),
          const SizedBox(height: AppSpacing.sm),
          if (alreadySaved)
            Text(
              'This weigh-in is already in recorded progress.',
              style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
            )
          else
            AppButton(
              label: 'Save latest to weigh-ins',
              isLoading: saving,
              onTap: saving ? null : onSave,
            ),
        ],
      ),
    );
  }
}

class _WorkoutCard extends StatelessWidget {
  const _WorkoutCard({required this.workouts});

  final List<PhoneWorkoutReading> workouts;

  @override
  Widget build(BuildContext context) {
    if (workouts.isEmpty) {
      return const EmptyState(
        title: 'No workouts in Health Connect',
        message: 'Exercise sessions from Google Fit from the last 30 days show here. Assigned gym sessions stay on the Progress tab.',
      );
    }
    return Column(
      children: [
        for (final workout in workouts)
          Padding(
            padding: const EdgeInsets.only(bottom: AppSpacing.sm),
            child: GlassCard(
              child: Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(workout.activity, style: AppType.headline.copyWith(color: AppColors.resolveText(context))),
                        const SizedBox(height: 4),
                        Text(
                          '${DateFormat('MMM d, h:mm a').format(workout.start.toLocal())} · ${formatWorkoutDuration(workout.duration)}',
                          style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
                        ),
                      ],
                    ),
                  ),
                  if (workout.energyKcal != null)
                    Text(
                      '${workout.energyKcal} kcal',
                      style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
                    ),
                ],
              ),
            ),
          ),
      ],
    );
  }
}

class _ActivitySummaryCard extends StatelessWidget {
  const _ActivitySummaryCard({required this.snapshot});

  final PhoneHealthSnapshot snapshot;

  @override
  Widget build(BuildContext context) {
    final distanceKm = snapshot.weeklyDistanceMeters <= 0 ? null : snapshot.weeklyDistanceMeters / 1000;
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Recorded activity', style: AppType.headline.copyWith(color: AppColors.resolveText(context))),
          const SizedBox(height: 8),
          Text(
            'Walking distance ${distanceKm == null ? '—' : '${distanceKm.toStringAsFixed(2)} km'}',
            style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
          ),
          Text(
            'Walking duration ${formatWorkoutDuration(snapshot.walkingDuration)}',
            style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
          ),
          Text(
            'Exercise sessions ${snapshot.workouts.length} · ${formatWorkoutDuration(snapshot.exerciseDuration)}',
            style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
          ),
          const SizedBox(height: 6),
          Text(
            'These Health Connect sessions are separate from assigned gym workouts and completed gym sessions.',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
        ],
      ),
    );
  }
}

class _BodyFatCard extends StatelessWidget {
  const _BodyFatCard({required this.readings});

  final List<PhoneBodyFatReading> readings;

  @override
  Widget build(BuildContext context) {
    final latest = readings.first;
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '${latest.percent.toStringAsFixed(1)}%',
            style: AppType.title2.copyWith(color: AppColors.resolveText(context)),
          ),
          Text(
            'Consumer estimate from ${latest.deviceName ?? 'Health Connect'}',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
        ],
      ),
    );
  }
}

class _SleepCard extends StatelessWidget {
  const _SleepCard({required this.readings});

  final List<PhoneSleepReading> readings;

  @override
  Widget build(BuildContext context) {
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          for (final row in readings.take(5))
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Text(
                '${DateFormat('MMM d').format(row.start.toLocal())} · ${row.minutes.round()} min asleep',
                style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
              ),
            ),
        ],
      ),
    );
  }
}
