import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// Takes photos with the camera app of the phone. The app itself needs no camera or storage permission: the camera app
/// takes the photo and hands the file over. Do not declare CAMERA in the manifest, Android would then ask for it.
class PhotoCamera {
  PhotoCamera([ImagePicker? picker]) : _picker = picker ?? ImagePicker();

  static const _pendingKey = 'camera_pending_form';

  final ImagePicker _picker;

  /// Phones only (the web build chooses files).
  bool get available =>
      !kIsWeb && (defaultTargetPlatform == TargetPlatform.android || defaultTargetPlatform == TargetPlatform.iOS);

  /// Opens the camera and returns the bytes of the JPEG, null when the user came back without a photo.
  /// [form] names the form that asked, so a photo lost with the app is given back to that form only (see [recover]).
  Future<Uint8List?> take(String form) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_pendingKey, form);
    try {
      // Large sensors go over the 10 MB limit (BR-17), so the photo is kept within 4096 px
      final file = await _picker.pickImage(
        source: ImageSource.camera,
        maxWidth: 4096,
        maxHeight: 4096,
        imageQuality: 92,
      );
      return await file?.readAsBytes();
    } finally {
      await prefs.remove(_pendingKey);
    }
  }

  /// The photo taken for [form] while Android had closed the app to free memory, null when there is none.
  Future<Uint8List?> recover(String form) async {
    if (kIsWeb || defaultTargetPlatform != TargetPlatform.android) return null;
    final prefs = await SharedPreferences.getInstance();
    if (prefs.getString(_pendingKey) != form) return null;
    final lost = await _picker.retrieveLostData();
    await prefs.remove(_pendingKey);
    final files = lost.files;
    return files == null || files.isEmpty ? null : files.first.readAsBytes();
  }
}

final photoCameraProvider = Provider<PhotoCamera>((ref) => PhotoCamera());

/// What the user reads when the camera cannot be used.
String cameraErrorText(Object error) => switch (error) {
      PlatformException(code: 'no_available_camera') => 'This phone has no camera app. Choose a picture instead.',
      PlatformException(code: 'camera_access_denied') =>
        'The app may not use the camera. Allow it in the phone settings, or choose a picture instead.',
      _ => 'Could not take the photo. Try again, or choose a picture instead.',
    };
