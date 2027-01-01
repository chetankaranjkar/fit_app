import 'package:flutter/cupertino.dart';

import '../../models/me_models.dart';
import '../../theme/app_colors.dart';
import '../../theme/app_theme.dart';
import '../../theme/app_typography.dart';
import '../../widgets/glass_card.dart';
import 'cycle_progress.dart';
import 'cycle_progress_section.dart';
import 'progress_insights.dart';
import 'transformation_analytics.dart';

class TransformationWorkspace extends StatefulWidget {
  const TransformationWorkspace({
    super.key,
    required this.rows,
    required this.range,
    required this.now,
    required this.report,
    this.profileHeightCm,
    this.customFrom,
    this.customTo,
  });

  final List<MeBodyMetricLog> rows;
  final ProgressDateRange range;
  final DateTime now;
  final CycleProgressReport? report;
  final num? profileHeightCm;
  final DateTime? customFrom;
  final DateTime? customTo;

  @override
  State<TransformationWorkspace> createState() => _TransformationWorkspaceState();
}

class _TransformationWorkspaceState extends State<TransformationWorkspace> {
  BodyMapPart _part = BodyMapPart.waist;
  TrendMetric _metric = TrendMetric.weight;

  @override
  Widget build(BuildContext context) {
    final windowed = TransformationAnalytics.inWindow(
      widget.rows,
      widget.range,
      widget.now,
      customFrom: widget.customFrom,
      customTo: widget.customTo,
    );
    final latest = TransformationAnalytics.latest(widget.rows);
    final height = TransformationAnalytics.latestHeight(widget.rows, widget.profileHeightCm);
    final bmi = TransformationAnalytics.estimateBmi(latest?.weight, height);
    final partPoints = TransformationAnalytics.partSeries(windowed, _part);
    final partComparison = TransformationAnalytics.compare(partPoints, 'cm');
    final latestWindow = TransformationAnalytics.latest(windowed);
    final latestPart = latestWindow == null ? null : TransformationAnalytics.readPart(latestWindow, _part);
    final trend = TransformationAnalytics.trendMetrics[_metric]!;
    final trendPoints = TransformationAnalytics.series(windowed, _metric);
    final text = AppColors.resolveText(context);
    final secondary = AppColors.resolveTextSecondary(context);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Current transformation program', style: AppType.headline.copyWith(color: text)),
              const SizedBox(height: 8),
              _fact(context, 'Assigned program', widget.report?.assignedProgramName ?? 'No program assigned'),
              _fact(
                context,
                'Program duration',
                widget.report?.programDurationDays == null ? 'Not recorded' : '${widget.report!.programDurationDays} days',
              ),
              _fact(
                context,
                'Current workout cycle',
                widget.report?.currentWorkoutCycle == null ? 'Not recorded' : 'Cycle ${widget.report!.currentWorkoutCycle}',
              ),
              _fact(
                context,
                'Current week and day',
                widget.report?.currentProgramWeek != null && widget.report?.currentProgramDay != null
                    ? 'Week ${widget.report!.currentProgramWeek} · Day ${widget.report!.currentProgramDay}'
                    : 'Not available',
              ),
              _fact(
                context,
                'Next assessment checkpoint',
                () {
                  final pending = widget.report?.checkpoints
                      .where((row) => row.status == 'Pending' || row.status == 'Overdue')
                      .toList();
                  if (pending == null || pending.isEmpty) {
                    return (widget.report?.checkpoints.isNotEmpty ?? false) ? 'No pending checkpoint' : 'None scheduled';
                  }
                  return '${pending.first.label} · ${pending.first.scheduledDate}';
                }(),
              ),
              Text(
                'A checkpoint is a scheduled opportunity. It is completed only when a measurement or photo set is recorded.',
                style: AppType.caption.copyWith(color: secondary),
              ),
              _fact(
                context,
                'Recorded completed workouts',
                '${widget.report?.recordedCompletedWorkouts ?? 0}',
              ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Body composition summary', style: AppType.headline.copyWith(color: text)),
              const SizedBox(height: 8),
              if (latest == null)
                Text('No body measurements are recorded yet.', style: AppType.caption.copyWith(color: secondary))
              else ...[
                _fact(context, 'Current weight', TransformationAnalytics.formatRecorded(latest.weight, 'kg')),
                _fact(context, 'Muscle mass', TransformationAnalytics.formatRecorded(latest.muscleMass, 'kg')),
                _fact(context, 'Body fat', TransformationAnalytics.formatRecorded(latest.bodyFatPercent, '%')),
                _fact(context, 'Waist', TransformationAnalytics.formatRecorded(latest.waistCm, 'cm')),
                _fact(context, 'Fat-free mass', TransformationAnalytics.formatRecorded(latest.fatFreeMassKg, 'kg')),
                _fact(
                  context,
                  'BMI estimate',
                  bmi == null ? 'Not enough recorded data' : '${bmi.toStringAsFixed(1)} · estimate only',
                ),
              ],
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Measurement comparison', style: AppType.headline.copyWith(color: text)),
              const SizedBox(height: 4),
              Text(
                'Baseline and latest recorded values in this window. Changes need two comparable readings.',
                style: AppType.caption.copyWith(color: secondary),
              ),
              const SizedBox(height: 8),
              for (final metric in TrendMetric.values)
                _comparisonTile(context, metric, windowed),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Body measurement map', style: AppType.headline.copyWith(color: text)),
              const SizedBox(height: 4),
              Text(
                'Select a region on the figure or use the labelled controls.',
                style: AppType.caption.copyWith(color: secondary),
              ),
              const SizedBox(height: 12),
              Row(
                children: [
                  Expanded(child: _Silhouette(view: 'Front', selected: _part, onSelect: (part) => setState(() => _part = part))),
                  Expanded(child: _Silhouette(view: 'Back', selected: _part, onSelect: (part) => setState(() => _part = part))),
                ],
              ),
              const SizedBox(height: 12),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  for (final entry in TransformationAnalytics.bodyParts.entries)
                    CupertinoButton(
                      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                      color: _part == entry.key ? AppColors.accent.withValues(alpha: 0.2) : AppColors.resolveSurface(context),
                      onPressed: () => setState(() => _part = entry.key),
                      child: Text(entry.value, style: AppType.caption.copyWith(color: text)),
                    ),
                ],
              ),
              const SizedBox(height: 12),
              Text(TransformationAnalytics.bodyParts[_part]!, style: AppType.subhead.copyWith(color: text)),
              Text(latestPart?.label ?? 'Not recorded', style: AppType.caption.copyWith(color: secondary)),
              _fact(context, 'Baseline', TransformationAnalytics.formatRecorded(partComparison.baseline, 'cm')),
              _fact(context, 'Latest', TransformationAnalytics.formatRecorded(partComparison.latest, 'cm')),
              _fact(context, 'Absolute change', partComparison.change == null ? 'Not compared' : partComparison.changeLabel),
              if (partComparison.note != null)
                Text(partComparison.note!, style: AppType.caption.copyWith(color: AppColors.warning)),
              if (partPoints.length < 2)
                Text(
                  partPoints.isEmpty
                      ? 'No recorded measurement for this region in the selected window.'
                      : 'A second recorded measurement is needed before a trend is drawn.',
                  style: AppType.caption.copyWith(color: secondary),
                )
              else
                Text(
                  'Recorded trend: ${partPoints.map((point) => point.value.toStringAsFixed(1)).join(' → ')} cm',
                  style: AppType.caption.copyWith(color: secondary),
                ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Historical trends', style: AppType.headline.copyWith(color: text)),
              const SizedBox(height: 8),
              Wrap(
                spacing: 8,
                runSpacing: 8,
                children: [
                  for (final metric in TrendMetric.values)
                    CupertinoButton(
                      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
                      color: _metric == metric ? AppColors.accent.withValues(alpha: 0.2) : AppColors.resolveSurface(context),
                      onPressed: () => setState(() => _metric = metric),
                      child: Text(
                        TransformationAnalytics.trendMetrics[metric]!.label,
                        style: AppType.caption.copyWith(color: text),
                      ),
                    ),
                ],
              ),
              const SizedBox(height: 8),
              if (trendPoints.length < 2)
                Text(
                  trendPoints.isEmpty
                      ? 'No recorded ${trend.label.toLowerCase()} values in this window.'
                      : ProgressInsights.notEnoughLoggedData,
                  style: AppType.caption.copyWith(color: secondary),
                )
              else
                Text(
                  '${trend.label} (${trend.unit}): ${trendPoints.map((point) => point.value.toStringAsFixed(1)).join(' → ')}',
                  style: AppType.caption.copyWith(color: secondary),
                ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.md),
        GlassCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Workout performance', style: AppType.headline.copyWith(color: text)),
              const SizedBox(height: 4),
              Text(
                'Recorded completed work only. A recorded best set is history, not a prompt to lift a maximum.',
                style: AppType.caption.copyWith(color: secondary),
              ),
              const SizedBox(height: 8),
              if (widget.report != null) CycleProgressSection(report: widget.report!),
            ],
          ),
        ),
      ],
    );
  }

  Widget _fact(BuildContext context, String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 6),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Expanded(child: Text(label, style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)))),
          const SizedBox(width: 8),
          Flexible(child: Text(value, textAlign: TextAlign.right, style: AppType.caption.copyWith(color: AppColors.resolveText(context)))),
        ],
      ),
    );
  }

  Widget _comparisonTile(BuildContext context, TrendMetric metric, List<MeBodyMetricLog> windowed) {
    final meta = TransformationAnalytics.trendMetrics[metric]!;
    final comparison = TransformationAnalytics.compare(
      TransformationAnalytics.series(windowed, metric),
      meta.unit,
      percentagePoints: metric == TrendMetric.bodyFat,
    );
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(meta.label, style: AppType.subhead.copyWith(color: AppColors.resolveText(context))),
          Text(
            'Baseline ${TransformationAnalytics.formatRecorded(comparison.baseline, meta.unit)} · Latest ${TransformationAnalytics.formatRecorded(comparison.latest, meta.unit)} · ${comparison.change == null ? 'Not compared' : comparison.changeLabel}',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          Text(
            '${comparison.baselineSource ?? 'Source not recorded'}${comparison.latestSource != null && comparison.latestSource != comparison.baselineSource ? ' → ${comparison.latestSource}' : ''}',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          if (comparison.note != null)
            Text(comparison.note!, style: AppType.caption.copyWith(color: AppColors.warning)),
        ],
      ),
    );
  }
}

class _Silhouette extends StatelessWidget {
  const _Silhouette({required this.view, required this.selected, required this.onSelect});

  final String view;
  final BodyMapPart selected;
  final ValueChanged<BodyMapPart> onSelect;

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Text(view, style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
        const SizedBox(height: 6),
        SizedBox(
          height: 220,
          child: CustomPaint(
            painter: _SilhouettePainter(
              selected: selected,
              fill: AppColors.resolveText(context).withValues(alpha: 0.08),
              stroke: AppColors.resolveBorder(context),
              active: AppColors.accent.withValues(alpha: 0.45),
            ),
            child: Stack(
              children: [
                for (final region in _regions)
                  Positioned(
                    left: region.left,
                    top: region.top,
                    width: region.width,
                    height: region.height,
                    child: Semantics(
                      button: true,
                      selected: selected == region.part,
                      label: 'Select ${TransformationAnalytics.bodyParts[region.part]}',
                      child: GestureDetector(
                        onTap: () => onSelect(region.part),
                        child: const SizedBox.expand(),
                      ),
                    ),
                  ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

class _Region {
  const _Region(this.part, this.left, this.top, this.width, this.height);
  final BodyMapPart part;
  final double left;
  final double top;
  final double width;
  final double height;
}

const _regions = [
  _Region(BodyMapPart.neck, 68, 28, 28, 18),
  _Region(BodyMapPart.shoulders, 36, 48, 92, 16),
  _Region(BodyMapPart.chest, 52, 66, 60, 24),
  _Region(BodyMapPart.biceps, 22, 66, 22, 36),
  _Region(BodyMapPart.forearms, 18, 104, 20, 32),
  _Region(BodyMapPart.waist, 54, 92, 56, 20),
  _Region(BodyMapPart.hips, 50, 112, 64, 18),
  _Region(BodyMapPart.thighs, 52, 132, 60, 40),
  _Region(BodyMapPart.calves, 54, 174, 56, 36),
];

class _SilhouettePainter extends CustomPainter {
  const _SilhouettePainter({
    required this.selected,
    required this.fill,
    required this.stroke,
    required this.active,
  });

  final BodyMapPart selected;
  final Color fill;
  final Color stroke;
  final Color active;

  @override
  void paint(Canvas canvas, Size size) {
    final body = Paint()
      ..color = fill
      ..style = PaintingStyle.fill;
    final outline = Paint()
      ..color = stroke
      ..style = PaintingStyle.stroke
      ..strokeWidth = 1.2;
    final path = Path()
      ..addOval(Rect.fromCenter(center: Offset(size.width / 2, 22), width: 28, height: 32))
      ..moveTo(size.width * 0.38, 40)
      ..lineTo(size.width * 0.22, 70)
      ..lineTo(size.width * 0.18, 140)
      ..lineTo(size.width * 0.28, 140)
      ..lineTo(size.width * 0.34, 100)
      ..lineTo(size.width * 0.34, 150)
      ..lineTo(size.width * 0.32, 210)
      ..lineTo(size.width * 0.44, 210)
      ..lineTo(size.width * 0.48, 150)
      ..lineTo(size.width * 0.52, 150)
      ..lineTo(size.width * 0.56, 210)
      ..lineTo(size.width * 0.68, 210)
      ..lineTo(size.width * 0.66, 150)
      ..lineTo(size.width * 0.66, 100)
      ..lineTo(size.width * 0.72, 140)
      ..lineTo(size.width * 0.82, 140)
      ..lineTo(size.width * 0.78, 70)
      ..lineTo(size.width * 0.62, 40)
      ..close();
    canvas.drawPath(path, body);
    canvas.drawPath(path, outline);

    final highlight = Paint()..color = active;
    for (final region in _regions) {
      if (region.part != selected) continue;
      canvas.drawRRect(
        RRect.fromRectAndRadius(
          Rect.fromLTWH(region.left, region.top, region.width, region.height),
          const Radius.circular(6),
        ),
        highlight,
      );
    }
  }

  @override
  bool shouldRepaint(covariant _SilhouettePainter oldDelegate) =>
      oldDelegate.selected != selected || oldDelegate.fill != fill;
}
