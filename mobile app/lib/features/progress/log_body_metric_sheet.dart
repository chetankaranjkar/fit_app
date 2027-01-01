import 'package:flutter/cupertino.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_exception.dart';
import '../../models/me_models.dart';
import '../../providers/me_providers.dart';
import '../../services/me_service.dart';
import '../../theme/app_colors.dart';
import '../../theme/app_theme.dart';
import '../../theme/app_typography.dart';
import '../../widgets/app_button.dart';
import '../../widgets/app_text_field.dart';

Future<bool?> showLogBodyMetricSheet(
  BuildContext context,
  WidgetRef ref, {
  MeBodyMetricLog? existing,
  bool fullAssessment = false,
}) {
  return showCupertinoModalPopup<bool>(
    context: context,
    builder: (ctx) => _LogBodyMetricSheet(
      existing: existing,
      startFull: fullAssessment || existing != null,
      onSaved: () {
        ref.invalidate(bodyMetricsProvider);
      },
    ),
  );
}

class _FieldSpec {
  const _FieldSpec(this.key, this.label, this.unit, this.group);
  final String key;
  final String label;
  final String unit;
  final String group;
}

const _fields = <_FieldSpec>[
  _FieldSpec('weightKg', 'Weight', 'kg', 'General'),
  _FieldSpec('heightCm', 'Height', 'cm', 'General'),
  _FieldSpec('bodyFatPct', 'Body fat', '%', 'Body composition'),
  _FieldSpec('muscleMassKg', 'Muscle mass', 'kg', 'Body composition'),
  _FieldSpec('skeletalMuscleMassKg', 'Skeletal muscle mass', 'kg', 'Body composition'),
  _FieldSpec('fatFreeMassKg', 'Fat-free mass', 'kg', 'Body composition'),
  _FieldSpec('visceralFatValue', 'Visceral fat', 'level or %', 'Body composition'),
  _FieldSpec('neckCm', 'Neck', 'cm', 'Upper body'),
  _FieldSpec('shouldersCm', 'Shoulders', 'cm', 'Upper body'),
  _FieldSpec('chestCm', 'Chest', 'cm', 'Upper body'),
  _FieldSpec('leftBicepsCm', 'Left biceps', 'cm', 'Upper body'),
  _FieldSpec('rightBicepsCm', 'Right biceps', 'cm', 'Upper body'),
  _FieldSpec('leftForearmCm', 'Left forearm', 'cm', 'Upper body'),
  _FieldSpec('rightForearmCm', 'Right forearm', 'cm', 'Upper body'),
  _FieldSpec('waistCm', 'Waist', 'cm', 'Lower body'),
  _FieldSpec('hipsCm', 'Hips', 'cm', 'Lower body'),
  _FieldSpec('leftThighCm', 'Left thigh', 'cm', 'Lower body'),
  _FieldSpec('rightThighCm', 'Right thigh', 'cm', 'Lower body'),
  _FieldSpec('leftCalfCm', 'Left calf', 'cm', 'Lower body'),
  _FieldSpec('rightCalfCm', 'Right calf', 'cm', 'Lower body'),
];

class _LogBodyMetricSheet extends StatefulWidget {
  const _LogBodyMetricSheet({
    required this.onSaved,
    required this.startFull,
    this.existing,
  });

  final VoidCallback onSaved;
  final bool startFull;
  final MeBodyMetricLog? existing;

  @override
  State<_LogBodyMetricSheet> createState() => _LogBodyMetricSheetState();
}

class _LogBodyMetricSheetState extends State<_LogBodyMetricSheet> {
  late bool _full;
  late final Map<String, TextEditingController> _controllers;
  final _notes = TextEditingController();
  final _device = TextEditingController();
  String _source = 'Manual';
  String _visceralUnit = 'Level';
  bool _review = false;
  bool _saving = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _full = widget.startFull;
    final existing = widget.existing;
    _controllers = {
      for (final field in _fields) field.key: TextEditingController(text: _existingText(existing, field.key)),
    };
    if (existing != null) {
      _notes.text = existing.measurementNotes ?? existing.notes ?? '';
      _device.text = existing.deviceName ?? '';
      _source = existing.measurementSource ?? 'Manual';
      _visceralUnit = existing.visceralFatUnit ?? 'Level';
    }
  }

  String _existingText(MeBodyMetricLog? row, String key) {
    if (row == null) return '';
    final value = switch (key) {
      'weightKg' => row.weight,
      'heightCm' => row.height,
      'bodyFatPct' => row.bodyFatPercent,
      'muscleMassKg' => row.muscleMass,
      'skeletalMuscleMassKg' => row.skeletalMuscleMassKg,
      'fatFreeMassKg' => row.fatFreeMassKg,
      'visceralFatValue' => row.visceralFatValue,
      'neckCm' => row.neckCm,
      'shouldersCm' => row.shouldersCm,
      'chestCm' => row.chestCm,
      'leftBicepsCm' => row.leftBicepsCm,
      'rightBicepsCm' => row.rightBicepsCm,
      'leftForearmCm' => row.leftForearmCm,
      'rightForearmCm' => row.rightForearmCm,
      'waistCm' => row.waistCm,
      'hipsCm' => row.hipsCm,
      'leftThighCm' => row.leftThighCm,
      'rightThighCm' => row.rightThighCm,
      'leftCalfCm' => row.leftCalfCm,
      'rightCalfCm' => row.rightCalfCm,
      _ => null,
    };
    return value == null ? '' : value.toString();
  }

  @override
  void dispose() {
    for (final controller in _controllers.values) {
      controller.dispose();
    }
    _notes.dispose();
    _device.dispose();
    super.dispose();
  }

  Map<String, dynamic>? _payload() {
    final fields = <String, dynamic>{};
    final clear = <String>[];
    for (final field in _fields) {
      final raw = _controllers[field.key]!.text.trim();
      if (raw.isEmpty) {
        if (widget.existing != null && _existingText(widget.existing, field.key).isNotEmpty) {
          clear.add(field.key[0].toUpperCase() + field.key.substring(1));
        }
        continue;
      }
      final value = double.tryParse(raw.replaceAll(',', '.'));
      if (value == null || value <= 0) {
        setState(() => _error = '${field.label} must be greater than zero.');
        return null;
      }
      if (field.key == 'bodyFatPct' && value > 100) {
        setState(() => _error = 'Body fat must be at most 100%.');
        return null;
      }
      fields[field.key] = value;
    }
    if (!_full) {
      if (fields['weightKg'] == null) {
        setState(() => _error = 'Enter your weight in kg.');
        return null;
      }
    } else if (fields.isEmpty) {
      setState(() => _error = 'Enter at least one measurement. Weight is optional when another value is recorded.');
      return null;
    }
    if (fields['visceralFatValue'] != null) fields['visceralFatUnit'] = _visceralUnit;
    final notes = _notes.text.trim();
    if (notes.isNotEmpty) {
      fields['notes'] = notes;
      fields['measurementNotes'] = notes;
    } else if (widget.existing != null) {
      clear.addAll(['Notes', 'MeasurementNotes']);
    }
    fields['measurementSource'] = _full ? _source : 'Manual';
    if (_device.text.trim().isNotEmpty) fields['deviceName'] = _device.text.trim();
    if (widget.existing != null) fields['clearFields'] = clear;
    if (widget.existing == null) {
      fields['clientRequestId'] = DateTime.now().microsecondsSinceEpoch.toString();
    }
    return fields;
  }

  Future<void> _save() async {
    if (_saving) return;
    final payload = _payload();
    if (payload == null) return;
    if (!_review) {
      setState(() {
        _review = true;
        _error = null;
      });
      return;
    }
    setState(() {
      _saving = true;
      _error = null;
    });
    try {
      if (widget.existing != null) {
        await MeService.instance.updateBodyMetric(widget.existing!.id, payload);
      } else {
        await MeService.instance.createBodyMetric(fields: payload);
      }
      if (!mounted) return;
      HapticFeedback.mediumImpact();
      widget.onSaved();
      Navigator.of(context).pop(true);
    } on ApiException catch (e) {
      if (!mounted) return;
      setState(() => _error = e.message.isEmpty ? 'Could not save metric.' : e.message);
    } catch (_) {
      if (!mounted) return;
      setState(() => _error = 'Something went wrong. Please try again.');
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final groups = ['General', 'Body composition', 'Upper body', 'Lower body'];
    return CupertinoPopupSurface(
      child: Container(
        color: AppColors.resolveBg(context),
        child: SafeArea(
          top: false,
          child: Padding(
            padding: EdgeInsets.only(
              left: AppSpacing.lg,
              right: AppSpacing.lg,
              top: AppSpacing.lg,
              bottom: MediaQuery.viewInsetsOf(context).bottom + AppSpacing.lg,
            ),
            child: ConstrainedBox(
              constraints: BoxConstraints(maxHeight: MediaQuery.sizeOf(context).height * 0.86),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(
                    widget.existing != null
                        ? 'Correct measurement'
                        : _full
                            ? 'Full body assessment'
                            : 'Quick weigh-in',
                    style: AppType.title3.copyWith(color: AppColors.resolveText(context)),
                  ),
                  const SizedBox(height: 6),
                  Text(
                    'Blank fields stay unrecorded. Missing values are not saved as zero.',
                    style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context)),
                  ),
                  if (widget.existing == null) ...[
                    const SizedBox(height: AppSpacing.md),
                    CupertinoSlidingSegmentedControl<bool>(
                      groupValue: _full,
                      children: const {
                        false: Padding(padding: EdgeInsets.symmetric(horizontal: 8), child: Text('Quick weigh-in')),
                        true: Padding(padding: EdgeInsets.symmetric(horizontal: 8), child: Text('Full assessment')),
                      },
                      onValueChanged: (value) {
                        if (value == null) return;
                        setState(() {
                          _full = value;
                          _review = false;
                        });
                      },
                    ),
                  ],
                  const SizedBox(height: AppSpacing.md),
                  Flexible(
                    child: SingleChildScrollView(
                      child: _review ? _reviewBody(context) : _formBody(context, groups),
                    ),
                  ),
                  if (_error != null) ...[
                    const SizedBox(height: AppSpacing.sm),
                    Text(_error!, style: AppType.footnote.copyWith(color: const Color(0xFFFF6961))),
                  ],
                  const SizedBox(height: AppSpacing.lg),
                  Row(
                    children: [
                      Expanded(
                        child: CupertinoButton(
                          onPressed: _saving
                              ? null
                              : () {
                                  if (_review) {
                                    setState(() => _review = false);
                                  } else {
                                    Navigator.of(context).pop(false);
                                  }
                                },
                          child: Text(
                            _review ? 'Back' : 'Cancel',
                            style: AppType.callout.copyWith(color: AppColors.resolveTextSecondary(context)),
                          ),
                        ),
                      ),
                      Expanded(
                        child: AppButton(
                          label: _review ? 'Save' : 'Review',
                          onTap: _save,
                          isLoading: _saving,
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _formBody(BuildContext context, List<String> groups) {
    if (!_full) {
      return Column(
        children: [
          AppTextField(
            controller: _controllers['weightKg']!,
            placeholder: 'Weight (kg)',
            prefixIcon: CupertinoIcons.gauge,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
          ),
          const SizedBox(height: AppSpacing.md),
          AppTextField(
            controller: _controllers['bodyFatPct']!,
            placeholder: 'Body fat % (optional)',
            prefixIcon: CupertinoIcons.percent,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
          ),
          const SizedBox(height: AppSpacing.md),
          AppTextField(
            controller: _notes,
            placeholder: 'Notes (optional)',
            prefixIcon: CupertinoIcons.text_bubble,
          ),
        ],
      );
    }

    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        for (final group in groups) ...[
          Text(group, style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
          const SizedBox(height: AppSpacing.sm),
          for (final field in _fields.where((item) => item.group == group)) ...[
            AppTextField(
              controller: _controllers[field.key]!,
              placeholder: '${field.label} (${field.unit})',
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
            ),
            const SizedBox(height: AppSpacing.sm),
          ],
          if (group == 'Body composition')
            CupertinoSlidingSegmentedControl<String>(
              groupValue: _visceralUnit,
              children: const {
                'Level': Padding(padding: EdgeInsets.symmetric(horizontal: 8), child: Text('Level')),
                'Percent': Padding(padding: EdgeInsets.symmetric(horizontal: 8), child: Text('Percent')),
              },
              onValueChanged: (value) {
                if (value != null) setState(() => _visceralUnit = value);
              },
            ),
          const SizedBox(height: AppSpacing.md),
        ],
        AppTextField(controller: _notes, placeholder: 'Notes (optional)'),
        const SizedBox(height: AppSpacing.sm),
        AppTextField(controller: _device, placeholder: 'Device name (optional)'),
        const SizedBox(height: AppSpacing.sm),
        Text('Source', style: AppType.caption.copyWith(color: AppColors.resolveTextSecondary(context))),
        const SizedBox(height: 6),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final source in const [
              ('Manual', 'Manual'),
              ('TrainerAssessment', 'Trainer assessment'),
              ('BodyCompositionAnalyzer', 'Analyzer'),
              ('SmartScale', 'Smart scale'),
              ('HealthConnect', 'Health Connect'),
            ])
              CupertinoButton(
                padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
                color: _source == source.$1 ? AppColors.resolveText(context).withValues(alpha: 0.12) : null,
                onPressed: () => setState(() => _source = source.$1),
                child: Text(source.$2, style: AppType.caption.copyWith(color: AppColors.resolveText(context))),
              ),
          ],
        ),
      ],
    );
  }

  Widget _reviewBody(BuildContext context) {
    final lines = <String>[];
    for (final field in _fields) {
      final raw = _controllers[field.key]!.text.trim();
      if (raw.isEmpty) continue;
      final unit = field.key == 'visceralFatValue' ? _visceralUnit : field.unit;
      lines.add('${field.label}: $raw $unit');
    }
    if (_notes.text.trim().isNotEmpty) lines.add('Notes: ${_notes.text.trim()}');
    lines.add('Source: $_source');
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('Review before saving', style: AppType.callout.copyWith(color: AppColors.resolveText(context))),
        const SizedBox(height: 8),
        for (final line in lines)
          Padding(
            padding: const EdgeInsets.only(bottom: 4),
            child: Text(line, style: AppType.footnote.copyWith(color: AppColors.resolveText(context))),
          ),
      ],
    );
  }
}
