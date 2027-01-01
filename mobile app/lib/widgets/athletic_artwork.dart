import 'package:flutter/cupertino.dart';
import '../theme/app_colors.dart';
import '../theme/app_typography.dart';

/// Decorative running-track geometry, isolated from content and semantics.
class AthleticArtwork extends StatelessWidget {
  const AthleticArtwork({super.key, this.color = AppColors.accent});
  final Color color;
  @override
  Widget build(BuildContext context) => ExcludeSemantics(
        child: CustomPaint(painter: _TrackPainter(color)),
      );
}

class _TrackPainter extends CustomPainter {
  const _TrackPainter(this.color);
  final Color color;
  @override
  void paint(Canvas canvas, Size size) {
    canvas.save();
    canvas.clipRect(Offset.zero & size);
    canvas.translate(size.width * .58, size.height * .48);
    canvas.rotate(-.55);
    final paint = Paint()
      ..color = color
      ..style = PaintingStyle.stroke
      ..strokeWidth = 2;
    for (var i = 0; i < 6; i++) {
      final width = 70.0 + i * 24;
      final height = 180.0 + i * 24;
      canvas.drawRRect(
          RRect.fromRectAndRadius(
            Rect.fromCenter(center: Offset.zero, width: width, height: height),
            Radius.circular(width / 2),
          ),
          paint);
    }
    canvas.restore();
  }

  @override
  bool shouldRepaint(covariant _TrackPainter oldDelegate) =>
      color != oldDelegate.color;
}

/// Small brand label followed by a responsive editorial headline.
class EditorialHeading extends StatelessWidget {
  const EditorialHeading(
      {super.key, required this.label, required this.title, this.trailing});
  final String label;
  final String title;
  final Widget? trailing;
  @override
  Widget build(BuildContext context) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(children: [
            Container(width: 18, height: 3, color: AppColors.accent),
            const SizedBox(width: 8),
            Expanded(
                child: Text(label.toUpperCase(),
                    style: AppType.caption.copyWith(
                        color: AppColors.resolveTextSecondary(context),
                        letterSpacing: 2,
                        fontWeight: FontWeight.w700))),
            if (trailing != null) trailing!,
          ]),
          const SizedBox(height: 16),
          Text(title,
              style: AppType.largeTitle.copyWith(
                  fontSize: 48,
                  height: .98,
                  letterSpacing: -2.3,
                  fontWeight: FontWeight.w800,
                  color: AppColors.resolveText(context))),
        ],
      );
}
