import 'package:fl_chart/fl_chart.dart';
import 'package:flutter/cupertino.dart';

import '../../theme/app_colors.dart';
import '../../theme/app_theme.dart';
import '../../theme/app_typography.dart';
import '../../widgets/empty_state.dart';
import '../../widgets/glass_card.dart';
import '../../widgets/section_header.dart';
import 'cycle_progress.dart';

class CycleProgressSection extends StatelessWidget {
  const CycleProgressSection({super.key, required this.report});

  final CycleProgressReport report;

  @override
  Widget build(BuildContext context) {
    final visits = report.periods.where((period) => period.recordedVisitDays != null).toList();
    final weights = report.periods.where((period) => period.measurement('Weight')?.latestRecorded != null).toList();
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        const SectionHeader(title: 'Cycle comparison'),
        const SizedBox(height: AppSpacing.sm),
        Text(
          'Recorded results only. Assigned targets stay separate, and a missing value is not treated as zero.',
          style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
        ),
        const SizedBox(height: AppSpacing.md),
        if (report.emptyMessage != null)
          GlassCard(
            child: EmptyState(
              title: 'No cycles to compare',
              message: report.emptyMessage!,
              icon: CupertinoIcons.chart_bar,
            ),
          )
        else ...[
          if (visits.length >= 2) _VisitChart(periods: visits),
          ...report.periods.map((period) => Padding(
                padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                child: _PeriodCard(period: period),
              )),
          if (report.periods.isNotEmpty && report.comparisons.isEmpty)
            Text(
              'A second started cycle is needed before results can be compared.',
              style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
            ),
          ...report.comparisons.map((comparison) => Padding(
                padding: const EdgeInsets.only(top: AppSpacing.sm),
                child: _ComparisonCard(comparison: comparison),
              )),
          if (weights.length >= 2)
            Padding(
              padding: const EdgeInsets.only(top: AppSpacing.sm),
              child: Text(
                'Cycles without a weigh-in are left off the weight comparison.',
                style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
              ),
            ),
        ],
      ],
    );
  }
}

class _VisitChart extends StatelessWidget {
  const _VisitChart({required this.periods});
  final List<CyclePeriod> periods;

  @override
  Widget build(BuildContext context) {
    final spots = <FlSpot>[
      for (var i = 0; i < periods.length; i++) FlSpot(i.toDouble(), periods[i].recordedVisitDays!.toDouble()),
    ];
    return Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.md),
      child: GlassCard(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Recorded check-in days', style: AppType.headline.copyWith(color: AppColors.resolveText(context))),
            const SizedBox(height: AppSpacing.md),
            SizedBox(
              height: 140,
              child: LineChart(
                LineChartData(
                  minY: 0,
                  gridData: const FlGridData(show: false),
                  borderData: FlBorderData(show: false),
                  titlesData: FlTitlesData(
                    topTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
                    rightTitles: const AxisTitles(sideTitles: SideTitles(showTitles: false)),
                    leftTitles: const AxisTitles(sideTitles: SideTitles(showTitles: true, reservedSize: 28)),
                    bottomTitles: AxisTitles(
                      sideTitles: SideTitles(
                        showTitles: true,
                        reservedSize: 28,
                        interval: 1,
                        getTitlesWidget: (value, _) {
                          final index = value.round();
                          if (index < 0 || index >= periods.length || index != value) return const SizedBox.shrink();
                          return Text(
                            periods[index].label,
                            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
                            overflow: TextOverflow.ellipsis,
                          );
                        },
                      ),
                    ),
                  ),
                  lineBarsData: [
                    LineChartBarData(
                      spots: spots,
                      isCurved: false,
                      color: AppColors.accent,
                      barWidth: 3,
                      dotData: const FlDotData(show: true),
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _PeriodCard extends StatelessWidget {
  const _PeriodCard({required this.period});
  final CyclePeriod period;

  @override
  Widget build(BuildContext context) {
    final weight = period.measurement('Weight');
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(period.label, style: AppType.headline.copyWith(color: AppColors.resolveText(context))),
          const SizedBox(height: 4),
          Text(
            [period.planName, if (period.reason != null) period.reason!].join(' · '),
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          const SizedBox(height: AppSpacing.sm),
          Text(
            'Visits: ${period.recordedVisitDays == null ? 'Not in a date window' : period.recordedVisitDays}',
            style: AppType.body.copyWith(color: AppColors.resolveText(context)),
          ),
          Text(
            'Completed workouts: ${period.completedWorkouts}',
            style: AppType.body.copyWith(color: AppColors.resolveText(context)),
          ),
          Text(
            period.volumeComparable
                ? 'Recorded volume: ${CycleProgressReport.recorded(period.recordedVolume, 'kg')}'
                : period.volumeNote,
            style: AppType.body.copyWith(color: AppColors.resolveText(context)),
          ),
          Text(
            'Latest weight: ${CycleProgressReport.recorded(weight?.latestRecorded, weight?.unit)}',
            style: AppType.body.copyWith(color: AppColors.resolveText(context)),
          ),
          ...period.exercises.map((exercise) => Text(
                '${exercise.exerciseName}: assigned ${exercise.assignedTargetsVary ? 'targets differ' : CycleProgressReport.recorded(exercise.assignedTarget, exercise.unit)} · recorded ${CycleProgressReport.recorded(exercise.recordedBest, exercise.unit)}',
                style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
              )),
        ],
      ),
    );
  }
}

class _ComparisonCard extends StatelessWidget {
  const _ComparisonCard({required this.comparison});
  final CycleComparison comparison;

  @override
  Widget build(BuildContext context) {
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '${comparison.planName}: ${comparison.earlierLabel} and ${comparison.laterLabel}',
            style: AppType.headline.copyWith(color: AppColors.resolveText(context)),
          ),
          ...comparison.exercises.map((exercise) => Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(
                  '${exercise.exerciseName}${exercise.earlierExerciseName == null ? '' : ' (earlier: ${exercise.earlierExerciseName})'}: '
                  'recorded ${CycleProgressReport.recorded(exercise.earlierRecorded, exercise.unit)} → ${CycleProgressReport.recorded(exercise.laterRecorded, exercise.unit)}. '
                  '${exercise.comparable ? CycleProgressReport.change(exercise.recordedChange, exercise.unit) : exercise.reason ?? 'Not compared'}. '
                  'Assigned ${CycleProgressReport.recorded(exercise.earlierAssignedTarget, exercise.unit)} → ${CycleProgressReport.recorded(exercise.laterAssignedTarget, exercise.unit)}.',
                  style: AppType.caption.copyWith(color: AppColors.resolveText(context)),
                ),
              )),
          ...comparison.measurements.map((row) => Padding(
                padding: const EdgeInsets.only(top: 6),
                child: Text(
                  '${row.metric}: ${CycleProgressReport.recorded(row.earlierRecorded, row.unit)} → ${CycleProgressReport.recorded(row.laterRecorded, row.unit)}. '
                  '${row.comparable ? CycleProgressReport.change(row.recordedChange, row.unit) : row.reason ?? 'Not compared'}.',
                  style: AppType.caption.copyWith(color: AppColors.resolveText(context)),
                ),
              )),
        ],
      ),
    );
  }
}
