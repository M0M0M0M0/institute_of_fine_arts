import 'dart:typed_data';

/// For platforms other than the web: saving a file is not supported.
/// Returns false so that the screen can tell the user.
Future<bool> saveBytesAsFile(Uint8List bytes, String fileName, {String mimeType = 'image/jpeg'}) async => false;
