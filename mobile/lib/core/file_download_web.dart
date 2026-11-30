import 'dart:js_interop';
import 'dart:typed_data';

import 'package:web/web.dart' as web;

/// Web version: makes a Blob of the bytes, sets it on an <a download> and clicks it so the browser saves the file.
Future<bool> saveBytesAsFile(Uint8List bytes, String fileName, {String mimeType = 'image/jpeg'}) async {
  // Blob with the picture and its content type
  final blob = web.Blob([bytes.toJS].toJS, web.BlobPropertyBag(type: mimeType));
  final url = web.URL.createObjectURL(blob);
  // Hidden <a> whose download attribute is the original file name
  final anchor = web.HTMLAnchorElement()
    ..href = url
    ..download = fileName
    ..style.display = 'none';
  web.document.body!.append(anchor);
  anchor.click();
  anchor.remove();
  // Release the temporary URL
  web.URL.revokeObjectURL(url);
  return true;
}
