import 'package:flutter_test/flutter_test.dart';
import 'package:pulsefit/models/me_models.dart';

void main() {
  test('missing measurement fields stay null and are not coerced to zero', () {
    final row = MeBodyMetricLog.fromJson({
      'id': 3,
      'loggedAt': '2027-01-01T00:00:00Z',
      'waistCm': 81,
    });

    expect(row.weight, isNull);
    expect(row.bodyFatPercent, isNull);
    expect(row.leftBicepsCm, isNull);
    expect(row.waistCm, 81);
  });
}
