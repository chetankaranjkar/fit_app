class HealthCsvRow {
  const HealthCsvRow({
    required this.measuredAt,
    this.weightKg,
    this.bodyFatPct,
    this.fatFreeMassKg,
    this.muscleMassKg,
    this.source = 'SmartScale',
    this.deviceName,
    this.originalUnit,
    this.sourceRecordId,
  });

  final DateTime measuredAt;
  final double? weightKg;
  final double? bodyFatPct;
  final double? fatFreeMassKg;
  final double? muscleMassKg;
  final String source;
  final String? deviceName;
  final String? originalUnit;
  final String? sourceRecordId;
}

/// Parses an authorized CSV export. Expected headers:
/// measuredAt,weightKg,bodyFatPct,fatFreeMassKg,muscleMassKg,source,deviceName,originalUnit,sourceRecordId
List<HealthCsvRow> parseHealthCsv(String raw) {
  final lines = raw
      .split(RegExp(r'\r?\n'))
      .map((line) => line.trim())
      .where((line) => line.isNotEmpty)
      .toList();
  if (lines.isEmpty) return const [];
  final headers = _split(lines.first).map((value) => value.toLowerCase()).toList();
  final rows = <HealthCsvRow>[];
  for (final line in lines.skip(1)) {
    final cells = _split(line);
    String? cell(String name) {
      final index = headers.indexOf(name.toLowerCase());
      if (index < 0 || index >= cells.length) return null;
      final value = cells[index].trim();
      return value.isEmpty ? null : value;
    }

    final at = DateTime.tryParse(cell('measuredat') ?? cell('date') ?? '');
    if (at == null) continue;
    final source = cell('source') ?? 'SmartScale';
    rows.add(
      HealthCsvRow(
        measuredAt: at,
        weightKg: double.tryParse(cell('weightkg') ?? cell('weight') ?? ''),
        bodyFatPct: double.tryParse(cell('bodyfatpct') ?? cell('bodyfat') ?? ''),
        fatFreeMassKg: double.tryParse(cell('fatfreemasskg') ?? ''),
        muscleMassKg: double.tryParse(cell('musclemasskg') ?? ''),
        source: source,
        deviceName: cell('devicename') ?? cell('device'),
        originalUnit: cell('originalunit') ?? cell('unit'),
        sourceRecordId: cell('sourcerecordid') ?? cell('id'),
      ),
    );
  }
  return rows;
}

List<String> _split(String line) {
  final cells = <String>[];
  final buffer = StringBuffer();
  var quoted = false;
  for (var i = 0; i < line.length; i++) {
    final char = line[i];
    if (char == '"') {
      quoted = !quoted;
      continue;
    }
    if (char == ',' && !quoted) {
      cells.add(buffer.toString());
      buffer.clear();
      continue;
    }
    buffer.write(char);
  }
  cells.add(buffer.toString());
  return cells;
}
