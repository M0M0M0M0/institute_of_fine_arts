// Saves a file: the web uses <a download>, other platforms the stub (not supported).
export 'file_download_stub.dart' if (dart.library.js_interop) 'file_download_web.dart';
