import 'package:flutter/cupertino.dart';
import 'package:uuid/uuid.dart';

import '../../services/me_service.dart';
import '../../theme/app_colors.dart';
import '../../theme/app_typography.dart';
import '../../widgets/glass_card.dart';

/// Optional self-reported feedback. Values are not measurements or prescriptions.
class SelfReportSection extends StatefulWidget {
  const SelfReportSection({super.key});

  @override
  State<SelfReportSection> createState() => _SelfReportSectionState();
}

class _SelfReportSectionState extends State<SelfReportSection> {
  var _energy = 3;
  var _saving = false;
  String? _message;

  Future<void> _save() async {
    setState(() {
      _saving = true;
      _message = null;
    });
    try {
      await MeService.instance.saveSelfReport(
        energyLevel: _energy,
        clientRequestId: const Uuid().v4(),
      );
      if (!mounted) return;
      setState(() => _message = 'Saved as self-reported feedback. This is not a measured result.');
    } catch (_) {
      if (!mounted) return;
      setState(() => _message = 'Could not save self-reported feedback.');
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return GlassCard(
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text('Self-reported feedback', style: AppType.title3.copyWith(color: AppColors.resolveText(context))),
          const SizedBox(height: 6),
          Text(
            'Optional personal report. This is not a measurement, diagnosis, or exercise prescription.',
            style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
          ),
          const SizedBox(height: 8),
          Text('Energy level $_energy of 5', style: AppType.footnote.copyWith(color: AppColors.resolveText(context))),
          CupertinoSlider(
            value: _energy.toDouble(),
            min: 1,
            max: 5,
            divisions: 4,
            onChanged: (value) => setState(() => _energy = value.round()),
          ),
          CupertinoButton(
            padding: EdgeInsets.zero,
            onPressed: _saving ? null : _save,
            child: Text(_saving ? 'Saving…' : 'Save self-report'),
          ),
          if (_message != null) Text(_message!, style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
        ],
      ),
    );
  }
}
