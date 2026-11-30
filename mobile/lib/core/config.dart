/// Address of the Web API.
/// Default: the API on this machine (http://localhost:5000 – the web app itself, the API is part of it). To change it when running:
///   flutter run -d chrome --dart-define=API_BASE_URL=http://192.168.1.10:5000
const apiBaseUrl = String.fromEnvironment(
  'API_BASE_URL',
  defaultValue: 'http://localhost:5000',
);
