import 'package:flutter/cupertino.dart';
import 'package:flutter_animate/flutter_animate.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/formatters.dart';
import '../../models/me_models.dart';
import '../../providers/me_providers.dart';
import '../../providers/ui_banner_provider.dart';
import '../../services/me_service.dart';
import '../../theme/app_colors.dart';
import '../../theme/app_theme.dart';
import '../../theme/app_typography.dart';
import '../../widgets/empty_state.dart';
import '../../widgets/app_icon_button.dart';
import '../../widgets/glass_card.dart';
import '../../widgets/athletic_artwork.dart';
import '../../widgets/press_scale.dart';
import '../../widgets/section_header.dart';
import '../../widgets/skeleton_shimmer.dart';
import '../../widgets/premium_background.dart';
import '../shell/shell_layout_metrics.dart';
import '../../providers/sync_status_provider.dart';
import '../../providers/workout_tracking_providers.dart';
import '../../widgets/sync_status_chip.dart';
import 'home_today_actions.dart';

class HomeScreen extends ConsumerWidget {
  const HomeScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    ref.watch(workoutSyncRefreshProvider);
    final dashboard = ref.watch(dashboardProvider);
    final checkIn = ref.watch(checkInBannerProvider);
    final topPad = MediaQuery.paddingOf(context).top;
    return CupertinoPageScaffold(
      backgroundColor: AppColors.resolveBg(context),
      child: Stack(
        children: [
          const Positioned.fill(child: PremiumBackground()),
          SafeArea(
            bottom: false,
            child: CustomScrollView(
              physics: const BouncingScrollPhysics(
                  parent: AlwaysScrollableScrollPhysics()),
              slivers: [
                SliverToBoxAdapter(
                    child: Padding(
                  padding: const EdgeInsets.fromLTRB(20, 16, 20, 8),
                  child: Row(children: [
                    const Icon(CupertinoIcons.flame_fill,
                        size: 22, color: AppColors.accent),
                    const SizedBox(width: 8),
                    Expanded(
                        child: Text('TIGER FITNESS',
                            style: AppType.caption.copyWith(
                                fontWeight: FontWeight.w800,
                                letterSpacing: 2,
                                color: AppColors.resolveText(context)))),
                    const SyncStatusChip(compact: true),
                    const SizedBox(width: 8),
                    AppIconButton(
                        icon: CupertinoIcons.person_crop_circle,
                        semanticLabel: 'Open profile',
                        onPressed: () => context.go('/profile'),
                        color: AppColors.resolveText(context),
                        size: 26),
                  ]),
                )),
                CupertinoSliverRefreshControl(
                  onRefresh: () async {
                    await MeService.instance.flushPendingWorkoutSessions();
                    ref.invalidate(dashboardProvider);
                    ref.invalidate(workoutTrackingDashboardProvider);
                    ref.invalidate(activeWorkoutProvider);
                    ref.invalidate(todayWorkoutProvider);
                    ref.invalidate(workoutSessionTemplateProvider);
                    ref.invalidate(billingAccessProvider);
                    ref.invalidate(onlinePaymentSummaryProvider);
                    ref.invalidate(workoutPlansProvider);
                    ref.invalidate(todayAssignedTemplateProvider);
                    invalidateSyncStatus(ref);
                  },
                ),
                dashboard.when(
                  loading: () =>
                      const SliverToBoxAdapter(child: _HomeSkeleton()),
                  error: (e, _) => SliverFillRemaining(
                    hasScrollBody: false,
                    child: ErrorStateView(
                      message: e.toString(),
                      onRetry: () => ref.refresh(dashboardProvider),
                    ),
                  ),
                  data: (data) => SliverPadding(
                    padding: EdgeInsets.fromLTRB(
                      AppSpacing.lg,
                      AppSpacing.lg,
                      AppSpacing.lg,
                      ShellLayoutMetrics.contentBottomPadding(context),
                    ),
                    sliver: SliverList(
                      delegate: SliverChildListDelegate([
                        _HomePerformanceHero(
                            profile: data.profile, summary: data.attendance),
                        const SizedBox(height: AppSpacing.lg),
                        HomeTodayActions(dashboard: data),
                        const SizedBox(height: AppSpacing.lg),
                        SectionHeader(
                          title: 'This week',
                          action: 'Progress',
                          onActionTap: () => context.go('/progress'),
                        ),
                        const SizedBox(height: AppSpacing.md),
                        _AttendanceStrip(summary: data.attendance),
                        const SizedBox(height: 32),
                        SectionHeader(
                          title: 'Schedule',
                          action: 'Workouts',
                          onActionTap: () => context.go('/workouts'),
                        ),
                        const SizedBox(height: AppSpacing.md),
                        if (data.upcomingSchedule.isEmpty)
                          const _NoUpcoming()
                        else
                          Column(
                            children: [
                              for (final s in data.upcomingSchedule.take(2))
                                Padding(
                                  padding: const EdgeInsets.only(
                                      bottom: AppSpacing.md),
                                  child: _ScheduleTile(schedule: s),
                                ),
                            ],
                          ),
                        const SizedBox(height: AppSpacing.xl),
                        _NotificationsLink(
                          notifications: data.recentNotifications,
                          onTap: () => context.push('/notifications'),
                        ),
                      ]),
                    ),
                  ),
                ),
              ],
            ),
          ),
          if (checkIn != null)
            Positioned(
              left: AppSpacing.lg,
              right: AppSpacing.lg,
              top: topPad + 6,
              child: _CheckInSuccessBanner(
                state: checkIn,
                onDismiss: () =>
                    ref.read(checkInBannerProvider.notifier).state = null,
              ),
            ),
        ],
      ),
    );
  }
}

class _CheckInSuccessBanner extends StatelessWidget {
  const _CheckInSuccessBanner({required this.state, required this.onDismiss});

  final CheckInBannerState state;
  final VoidCallback onDismiss;

  @override
  Widget build(BuildContext context) {
    return GlassCard(
      radius: AppRadius.lg,
      padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.lg, vertical: AppSpacing.md),
      tint: AppColors.success.withValues(alpha: 0.12),
      child: Row(
        children: [
          const Icon(CupertinoIcons.checkmark_seal_fill,
              color: AppColors.success, size: 26),
          const SizedBox(width: AppSpacing.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  state.title,
                  style: AppType.headline
                      .copyWith(color: AppColors.resolveText(context)),
                ),
                Text(
                  state.subtitle,
                  style: AppType.footnote
                      .copyWith(color: AppColors.resolveTextSecondary(context)),
                ),
              ],
            ),
          ),
          AppIconButton(
            icon: CupertinoIcons.xmark_circle_fill,
            semanticLabel: 'Dismiss check-in banner',
            onPressed: onDismiss,
            color: AppColors.resolveTextSecondary(context),
            size: 22,
          ),
        ],
      ),
    )
        .animate()
        .fadeIn(duration: 280.ms)
        .slideY(begin: -0.06, end: 0, curve: Curves.easeOutCubic);
  }
}

class _NotificationsLink extends StatelessWidget {
  const _NotificationsLink({required this.notifications, required this.onTap});

  final List<MeNotification> notifications;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final unread = notifications.where((n) => !n.isRead).length;
    final subtitle = notifications.isEmpty
        ? 'No updates yet'
        : unread > 0
            ? '$unread unread · tap to open'
            : '${notifications.length} recent · tap to open';
    return PressScale(
      onTap: onTap,
      child: GlassCard(
        padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.lg, vertical: AppSpacing.md),
        child: Row(
          children: [
            const Icon(CupertinoIcons.bell, color: AppColors.accent, size: 20),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    'Notifications',
                    style: AppType.headline
                        .copyWith(color: AppColors.resolveText(context)),
                  ),
                  Text(
                    subtitle,
                    style: AppType.footnote.copyWith(
                      color: AppColors.resolveTextSecondary(context),
                    ),
                  ),
                ],
              ),
            ),
            Icon(CupertinoIcons.chevron_right,
                size: 16, color: AppColors.resolveTextSecondary(context)),
          ],
        ),
      ),
    );
  }
}

class _HomePerformanceHero extends StatelessWidget {
  const _HomePerformanceHero({required this.profile, required this.summary});
  final MeProfile profile;
  final MeAttendanceSummary summary;
  static const _ink = Color(0xFF24170F);
  @override
  Widget build(BuildContext context) {
    final name = profile.firstName.isEmpty ? 'there' : profile.firstName;
    return Container(
      key: const Key('home-performance-hero'),
      clipBehavior: Clip.antiAlias,
      decoration: BoxDecoration(
          color: const Color(0xFFFF743D),
          borderRadius: BorderRadius.circular(28)),
      child: Stack(children: [
        const Positioned(
            right: -100,
            top: 0,
            bottom: 0,
            width: 300,
            child: AthleticArtwork(color: Color(0x4524170F))),
        Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text('${Fmt.greeting(DateTime.now())}, $name.',
                      style: AppType.subhead
                          .copyWith(color: _ink, fontWeight: FontWeight.w600)),
                  const SizedBox(height: 18),
                  Text('OWN\nTODAY.',
                      style: AppType.largeTitle.copyWith(
                          color: _ink,
                          fontSize: 68,
                          fontWeight: FontWeight.w800,
                          height: .88,
                          letterSpacing: -3.8)),
                  const SizedBox(height: 18),
                  Text(Fmt.weekdayWithDate(DateTime.now()),
                      style: AppType.caption.copyWith(color: _ink)),
                  const SizedBox(height: 20),
                  Container(height: 1, color: const Color(0x4024170F)),
                  const SizedBox(height: 16),
                  Wrap(spacing: 32, runSpacing: 12, children: [
                    _HeroVisitMetric(
                        value: summary.totalThisWeek,
                        label: 'VISITS THIS WEEK'),
                    _HeroVisitMetric(
                        value: summary.totalThisMonth, label: 'THIS MONTH'),
                  ]),
                ])),
      ]),
    );
  }
}

class _HeroVisitMetric extends StatelessWidget {
  const _HeroVisitMetric({required this.value, required this.label});
  final int value;
  final String label;
  @override
  Widget build(BuildContext context) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('$value'.padLeft(2, '0'),
              style: AppType.title1.copyWith(
                  color: _HomePerformanceHero._ink,
                  fontWeight: FontWeight.w800,
                  letterSpacing: -1)),
          const SizedBox(height: 4),
          Text(label,
              style: AppType.caption.copyWith(
                  color: _HomePerformanceHero._ink,
                  fontSize: 10,
                  letterSpacing: 1,
                  fontWeight: FontWeight.w600)),
        ],
      );
}

class _AttendanceStrip extends StatelessWidget {
  const _AttendanceStrip({required this.summary});
  final MeAttendanceSummary summary;

  @override
  Widget build(BuildContext context) {
    final last7 = summary.last30Days.length >= 7
        ? summary.last30Days.sublist(summary.last30Days.length - 7)
        : summary.last30Days;

    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [for (final day in last7) _DayDot(day: day)],
          ),
        ],
      ),
    );
  }
}

class _DayDot extends StatelessWidget {
  const _DayDot({required this.day});
  final MeAttendanceDay day;

  @override
  Widget build(BuildContext context) {
    final isDark = CupertinoTheme.of(context).brightness == Brightness.dark;
    final isToday = _isSameDay(day.date.toLocal(), DateTime.now());
    final baseColor = isDark ? AppColors.borderDark : AppColors.borderLight;

    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(
          _shortWeekday(day.date),
          style: AppType.caption.copyWith(
            color: day.visited
                ? AppColors.accent
                : AppColors.resolveTextSecondary(context),
            fontWeight: day.visited ? FontWeight.w700 : FontWeight.w400,
          ),
        ),
        const SizedBox(height: 6),
        Container(
          width: 30,
          height: 30,
          alignment: Alignment.center,
          decoration: BoxDecoration(
            color: day.visited
                ? AppColors.accent
                : baseColor.withValues(alpha: 0.5),
            borderRadius: BorderRadius.circular(10),
            border:
                isToday ? Border.all(color: AppColors.accent, width: 2) : null,
          ),
          child: day.visited
              ? const Icon(CupertinoIcons.check_mark,
                  size: 14, color: CupertinoColors.white)
              : null,
        ),
      ],
    );
  }

  static String _shortWeekday(DateTime d) {
    const labels = ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su'];
    return labels[(d.toLocal().weekday - 1).clamp(0, 6)];
  }

  static bool _isSameDay(DateTime a, DateTime b) =>
      a.year == b.year && a.month == b.month && a.day == b.day;
}

class _ScheduleTile extends StatelessWidget {
  const _ScheduleTile({required this.schedule});
  final MeUpcomingSchedule schedule;

  @override
  Widget build(BuildContext context) {
    return PressScale(
      onTap: () {},
      child: GlassCard(
        child: Row(
          children: [
            Container(
              width: 46,
              height: 46,
              alignment: Alignment.center,
              decoration: BoxDecoration(
                color: AppColors.resolveSurfaceAlt(context),
                borderRadius: BorderRadius.circular(AppRadius.md),
              ),
              child: const Icon(CupertinoIcons.flame_fill,
                  color: AppColors.accent, size: 20),
            ),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    schedule.title,
                    style: AppType.headline
                        .copyWith(color: AppColors.resolveText(context)),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    [
                      if (schedule.dayOfWeek != null) schedule.dayOfWeek,
                      if (schedule.startTime != null) schedule.startTime,
                      if (schedule.trainerName != null)
                        'with ${schedule.trainerName}',
                    ].whereType<String>().join(' · '),
                    style: AppType.footnote.copyWith(
                      color: AppColors.resolveTextSecondary(context),
                    ),
                  ),
                ],
              ),
            ),
            Icon(CupertinoIcons.chevron_right,
                size: 16, color: AppColors.resolveTextSecondary(context)),
          ],
        ),
      ),
    );
  }
}

class _NoUpcoming extends StatelessWidget {
  const _NoUpcoming();

  @override
  Widget build(BuildContext context) {
    return GlassCard(
      child: Row(
        children: [
          Container(
            width: 44,
            height: 44,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: [
                  AppColors.accent.withValues(alpha: 0.22),
                  AppColors.accentSoft.withValues(alpha: 0.12),
                ],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
              borderRadius: BorderRadius.circular(AppRadius.md),
              border: Border.all(
                color: AppColors.accent.withValues(alpha: 0.3),
                width: 0.8,
              ),
            ),
            child: const Icon(CupertinoIcons.calendar_badge_plus,
                color: AppColors.accent),
          ),
          const SizedBox(width: AppSpacing.md),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'No upcoming workouts',
                  style: AppType.headline
                      .copyWith(color: AppColors.resolveText(context)),
                ),
                const SizedBox(height: 2),
                Text(
                  'Browse plans to get started.',
                  style: AppType.footnote.copyWith(
                    color: AppColors.resolveTextSecondary(context),
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

class _HomeSkeleton extends StatelessWidget {
  const _HomeSkeleton();

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.lg,
        AppSpacing.lg,
        ShellLayoutMetrics.contentBottomPadding(context),
      ),
      child: const Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SkeletonBlock(height: 18, width: 120),
          SizedBox(height: 8),
          SkeletonBlock(height: 32, width: 200),
          SizedBox(height: AppSpacing.lg),
          SkeletonBlock(height: 145),
          SizedBox(height: AppSpacing.lg),
          Row(
            children: [
              Expanded(child: SkeletonBlock(height: 100)),
              SizedBox(width: AppSpacing.md),
              Expanded(child: SkeletonBlock(height: 100)),
              SizedBox(width: AppSpacing.md),
              Expanded(child: SkeletonBlock(height: 100)),
            ],
          ),
          SizedBox(height: AppSpacing.xl),
          SkeletonBlock(height: 80),
          SizedBox(height: AppSpacing.md),
          SkeletonBlock(height: 80),
        ],
      ),
    );
  }
}
