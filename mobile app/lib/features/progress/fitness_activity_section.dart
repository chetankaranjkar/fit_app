import 'package:flutter/cupertino.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../theme/app_colors.dart';
import '../../theme/app_typography.dart';
import '../../widgets/glass_card.dart';
import '../../widgets/section_header.dart';
import '../phone_health/phone_health_provider.dart';
import '../phone_health/phone_health_snapshot.dart';

class FitnessActivitySection extends ConsumerStatefulWidget {
  const FitnessActivitySection({super.key, required this.completedGymSessions});

  final int completedGymSessions;

  @override
  ConsumerState<FitnessActivitySection> createState() => _FitnessActivitySectionState();
}

class _FitnessActivitySectionState extends ConsumerState<FitnessActivitySection> {
  PhoneHealthSnapshot? _snapshot;
  String? _status;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) => _load());
  }

  Future<void> _load() async {
    final source = ref.read(phoneHealthSourceProvider);
    try {
      if (!await source.isAvailable()) {
        if (mounted) setState(() => _status = 'No Health Connect device is connected.');
        return;
      }
      if (!await source.hasReadAccess()) {
        if (mounted) setState(() => _status = 'Health Connect permission is not granted.');
        return;
      }
      final snapshot = await source.read(now: DateTime.now());
      if (!mounted) return;
      setState(() {
        _snapshot = snapshot;
        _status = null;
      });
    } catch (_) {
      if (mounted) setState(() => _status = 'Health Connect activity could not be read.');
    }
  }

  @override
  Widget build(BuildContext context) {
    final snapshot = _snapshot;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        const SectionHeader(title: 'Recorded activity'),
        const SizedBox(height: 8),
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                'Completed gym sessions ${widget.completedGymSessions}',
                style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
              ),
              const SizedBox(height: 6),
              if (_status != null)
                Text(_status!, style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)))
              else if (snapshot == null)
                const CupertinoActivityIndicator()
              else ...[
                Text(
                  'Steps today ${snapshot.stepsToday ?? '—'}',
                  style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                ),
                Text(
                  'Walking distance ${snapshot.weeklyDistanceMeters <= 0 ? '—' : '${(snapshot.weeklyDistanceMeters / 1000).toStringAsFixed(2)} km'}',
                  style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                ),
                Text(
                  'Walking duration ${formatWorkoutDuration(snapshot.walkingDuration)}',
                  style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                ),
                Text(
                  'Health Connect workouts ${snapshot.workouts.length}',
                  style: AppType.subhead.copyWith(color: AppColors.resolveText(context)),
                ),
              ],
              const SizedBox(height: 8),
              Text(
                'Assigned gym workouts, completed gym sessions, and Health Connect activity stay separate so the same session is not counted twice.',
                style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context), height: 1.35),
              ),
              const SizedBox(height: 8),
              CupertinoButton(
                padding: EdgeInsets.zero,
                onPressed: () => context.push('/progress/google-fit'),
                child: Text('Open Google Fit', style: AppType.caption.copyWith(color: AppColors.neonCyan)),
              ),
            ],
          ),
        ),
      ],
    );
  }
}
