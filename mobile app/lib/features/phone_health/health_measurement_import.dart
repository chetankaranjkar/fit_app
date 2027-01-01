import '../../core/api_exception.dart';
import '../../services/me_service.dart';
import 'health_sync_store.dart';
import 'phone_health_snapshot.dart';

class HealthImportResult {
  const HealthImportResult({
    required this.imported,
    required this.skipped,
    required this.queued,
    this.message,
  });

  final int imported;
  final int skipped;
  final int queued;
  final String? message;
}

String healthClientRequestId(String sourceRecordId) {
  final raw = 'hc:$sourceRecordId';
  return raw.length <= 64 ? raw : raw.substring(0, 64);
}

bool importedMeasurementAlreadySaved({
  required Iterable<({String? sourceRecordId, String? source})> recorded,
  required String? sourceRecordId,
}) {
  if (sourceRecordId == null || sourceRecordId.isEmpty) return false;
  return recorded.any((row) => row.sourceRecordId == sourceRecordId);
}

/// Posts Health Connect weigh-ins through the existing body-metrics API.
/// Manual rows are left unchanged. Duplicate source ids return the existing row.
class HealthMeasurementImport {
  HealthMeasurementImport({
    MeService? me,
    HealthSyncStore? store,
  })  : _me = me ?? MeService.instance,
        _store = store ?? HealthSyncStore.instance;

  final MeService _me;
  final HealthSyncStore _store;

  Future<HealthImportResult> importSnapshot({
    required PhoneHealthSnapshot snapshot,
    required Iterable<({String? sourceRecordId, String? source, DateTime at, num? weight})> recorded,
  }) async {
    await retryQueued();
    var imported = 0;
    var skipped = 0;
    var queued = 0;
    String? message;
    final lastSync = await _store.lastSyncedAt();

    for (final weight in snapshot.weights) {
      if (lastSync != null && weight.recordedAt.isBefore(lastSync.subtract(const Duration(days: 1)))) {
        skipped++;
        continue;
      }
      if (importedMeasurementAlreadySaved(
        recorded: recorded.map((row) => (sourceRecordId: row.sourceRecordId, source: row.source)),
        sourceRecordId: weight.sourceRecordId,
      )) {
        skipped++;
        continue;
      }
      final fat = snapshot.bodyFat.where((row) => sameLocalDay(row.recordedAt, weight.recordedAt)).firstOrNull;
      final lean = snapshot.leanMass.where((row) => sameLocalDay(row.recordedAt, weight.recordedAt)).firstOrNull;
      final payload = <String, dynamic>{
        'weightKg': weight.kilograms,
        if (fat != null) 'bodyFatPct': fat.percent,
        if (lean != null) 'fatFreeMassKg': lean.kilograms,
        'measurementDate': weight.recordedAt.toUtc().toIso8601String(),
        'measurementSource': 'HealthConnect',
        'deviceName': weight.deviceName,
        'originalUnit': weight.originalUnit ?? 'KILOGRAM',
        'measurementType': fat != null || lean != null ? 'Composition' : 'Weight',
        if (weight.sourceRecordId != null) 'sourceRecordId': weight.sourceRecordId,
        if (weight.sourceRecordId != null) 'clientRequestId': healthClientRequestId(weight.sourceRecordId!),
        'notes': 'Imported from Health Connect. Manual weigh-ins are left unchanged.',
      };
      try {
        await _me.createBodyMetric(
          weightKg: weight.kilograms,
          bodyFatPct: fat?.percent,
          notes: payload['notes'] as String,
          measurementDate: weight.recordedAt,
          measurementSource: 'HealthConnect',
          clientRequestId: payload['clientRequestId'] as String?,
          fields: {
            if (lean != null) 'fatFreeMassKg': lean.kilograms,
            if (weight.deviceName != null) 'deviceName': weight.deviceName,
            'originalUnit': payload['originalUnit'],
            'measurementType': payload['measurementType'],
            if (weight.sourceRecordId != null) 'sourceRecordId': weight.sourceRecordId,
          },
        );
        imported++;
      } on ApiException catch (error) {
        if (error.isNetwork) {
          await _store.enqueue(payload);
          queued++;
        } else {
          message = error.message;
        }
      } catch (error) {
        await _store.enqueue(payload);
        queued++;
        message = error.toString();
      }
    }

    if (imported > 0 || queued == 0) {
      await _store.markSynced(DateTime.now().toUtc());
    }
    return HealthImportResult(imported: imported, skipped: skipped, queued: queued, message: message);
  }

  Future<int> retryQueued() async {
    final pending = await _store.pending();
    if (pending.isEmpty) return 0;
    final remaining = <Map<String, dynamic>>[];
    var sent = 0;
    for (final payload in pending) {
      try {
        await _me.createBodyMetric(
          weightKg: (payload['weightKg'] as num?)?.toDouble(),
          bodyFatPct: (payload['bodyFatPct'] as num?)?.toDouble(),
          notes: payload['notes'] as String?,
          measurementDate: DateTime.tryParse(payload['measurementDate']?.toString() ?? ''),
          measurementSource: payload['measurementSource'] as String?,
          clientRequestId: payload['clientRequestId'] as String?,
          fields: {
            if (payload['fatFreeMassKg'] != null) 'fatFreeMassKg': payload['fatFreeMassKg'],
            if (payload['deviceName'] != null) 'deviceName': payload['deviceName'],
            if (payload['originalUnit'] != null) 'originalUnit': payload['originalUnit'],
            if (payload['measurementType'] != null) 'measurementType': payload['measurementType'],
            if (payload['sourceRecordId'] != null) 'sourceRecordId': payload['sourceRecordId'],
          },
        );
        sent++;
      } catch (_) {
        remaining.add(payload);
      }
    }
    await _store.replacePending(remaining);
    return sent;
  }
}
