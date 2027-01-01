import 'dart:convert';

import 'package:shared_preferences/shared_preferences.dart';

class HealthSyncStore {
  HealthSyncStore._();
  static final HealthSyncStore instance = HealthSyncStore._();

  static const _pendingKey = 'pulsefit_health_import_queue';
  static const _syncedKey = 'pulsefit_health_last_sync';
  static const _statusKey = 'pulsefit_health_sync_status';

  Future<List<Map<String, dynamic>>> pending() async {
    final prefs = await SharedPreferences.getInstance();
    final raw = prefs.getString(_pendingKey);
    if (raw == null || raw.isEmpty) return [];
    final decoded = jsonDecode(raw);
    if (decoded is! List) return [];
    return decoded.whereType<Map>().map((row) => row.cast<String, dynamic>()).toList();
  }

  Future<void> enqueue(Map<String, dynamic> payload) async {
    final rows = await pending();
    final id = payload['sourceRecordId']?.toString();
    if (id != null && rows.any((row) => row['sourceRecordId']?.toString() == id)) {
      return;
    }
    rows.add(payload);
    await replacePending(rows);
  }

  Future<void> replacePending(List<Map<String, dynamic>> rows) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_pendingKey, jsonEncode(rows));
  }

  Future<DateTime?> lastSyncedAt() async {
    final prefs = await SharedPreferences.getInstance();
    return DateTime.tryParse(prefs.getString(_syncedKey) ?? '');
  }

  Future<void> markSynced(DateTime at) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_syncedKey, at.toUtc().toIso8601String());
  }

  Future<String?> status() async {
    final prefs = await SharedPreferences.getInstance();
    return prefs.getString(_statusKey);
  }

  Future<void> setStatus(String value) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_statusKey, value);
  }
}
