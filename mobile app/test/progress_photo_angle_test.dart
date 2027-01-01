import 'package:flutter_test/flutter_test.dart';
import 'package:pulsefit/models/me_models.dart';

void main() {
  test('legacy side photos stay separate from left and right', () {
    expect(normalizePhotoAngle('Side'), 'Side');
    expect(samePhotoAngle('Side', 'LeftSide'), isFalse);
    expect(samePhotoAngle('left', 'LeftSide'), isTrue);
    expect(photoAngleLabel('RightSide'), 'Right side');
  });

  test('missing photo fields stay null', () {
    final photo = MeProgressPhoto.fromJson({
      'id': 4,
      'userId': 6,
      'imageUrl': '/api/media/progress-photos/4',
      'imageType': 'Front',
      'imageDate': '2027-01-01T00:00:00Z',
    });
    expect(photo.photoSetKey, isNull);
    expect(photo.bodyMetricsLogId, isNull);
    expect(photo.notes, isNull);
  });
}
