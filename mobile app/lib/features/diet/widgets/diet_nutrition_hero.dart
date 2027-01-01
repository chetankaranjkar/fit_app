import 'package:flutter/cupertino.dart';
import '../../../models/me_models.dart';
import '../../../theme/app_typography.dart';
import '../../../widgets/athletic_artwork.dart';
import '../diet_assigned_foods.dart';

/// Assigned nutrition targets, kept distinct from recorded intake.
class DietNutritionHero extends StatelessWidget {
  const DietNutritionHero({super.key, required this.plan});
  final MeDietPlan plan;
  static const _ink = Color(0xFF203A2B);
  static const _muted = Color(0xFF4D6554);
  @override
  Widget build(BuildContext context) => Container(
        clipBehavior: Clip.antiAlias,
        decoration: BoxDecoration(
            color: const Color(0xFFDDE9D8),
            borderRadius: BorderRadius.circular(28)),
        child: Stack(children: [
          const Positioned(
              right: -48,
              top: -60,
              width: 180,
              height: 190,
              child: AthleticArtwork(color: Color(0x334D6554))),
          Padding(
              padding: const EdgeInsets.all(24),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(DietCopy.assignedDiet.toUpperCase(),
                      style: AppType.caption.copyWith(
                          color: _muted,
                          letterSpacing: 1.5,
                          fontWeight: FontWeight.w700)),
                  const SizedBox(height: 12),
                  Text(plan.planName,
                      style: AppType.title2
                          .copyWith(color: _ink, fontWeight: FontWeight.w700)),
                  if (plan.goalType.isNotEmpty) ...[
                    const SizedBox(height: 6),
                    Text(plan.goalType,
                        style: AppType.subhead.copyWith(color: _muted)),
                  ],
                  const SizedBox(height: 28),
                  Text(DietCopy.plannedDailyTarget,
                      style: AppType.footnote.copyWith(color: _muted)),
                  const SizedBox(height: 4),
                  Wrap(
                      crossAxisAlignment: WrapCrossAlignment.end,
                      spacing: 8,
                      children: [
                        Text('${plan.calories}',
                            style: AppType.largeTitle.copyWith(
                                fontSize: 56,
                                letterSpacing: -2.5,
                                height: 1,
                                color: _ink)),
                        Padding(
                            padding: const EdgeInsets.only(bottom: 6),
                            child: Text('kcal assigned',
                                style:
                                    AppType.footnote.copyWith(color: _muted))),
                      ]),
                  const SizedBox(height: 24),
                  Container(height: 1, color: const Color(0x33203A2B)),
                  const SizedBox(height: 20),
                  Wrap(spacing: 28, runSpacing: 16, children: [
                    if (plan.proteinGrams != null)
                      _macro('PROTEIN', plan.proteinGrams!),
                    if (plan.carbsGrams != null)
                      _macro('CARBS', plan.carbsGrams!),
                    if (plan.fatsGrams != null) _macro('FAT', plan.fatsGrams!),
                  ]),
                ],
              )),
        ]),
      );
  Widget _macro(String label, num value) => Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('${value.round()} g',
              style: AppType.title3.copyWith(color: _ink)),
          const SizedBox(height: 4),
          Text(label,
              style: AppType.caption.copyWith(color: _muted, letterSpacing: 1)),
        ],
      );
}
