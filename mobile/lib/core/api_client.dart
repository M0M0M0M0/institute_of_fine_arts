import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import 'config.dart';
import 'token_storage.dart';

/// Token storage shared by the whole app.
final tokenStorageProvider = Provider<TokenStorage>((ref) => TokenStorage());

/// Counts the times the server answered 401 to a signed-in request: the session ended on the server (account locked,
/// role or password changed, token expired). The auth controller listens and signs the user out.
final sessionEndedProvider = NotifierProvider<SessionEndedSignal, int>(SessionEndedSignal.new);

class SessionEndedSignal extends Notifier<int> {
  @override
  int build() => 0;

  void signal() => state++;
}

/// Shared Dio: base URL of the API + the Authorization header once signed in.
final dioProvider = Provider<Dio>((ref) {
  final storage = ref.watch(tokenStorageProvider);
  final dio = Dio(BaseOptions(
    baseUrl: apiBaseUrl,
    connectTimeout: const Duration(seconds: 10),
    receiveTimeout: const Duration(seconds: 20),
  ));

  dio.interceptors.add(InterceptorsWrapper(
    onRequest: (options, handler) async {
      final token = await storage.read();
      if (token != null) {
        options.headers['Authorization'] = 'Bearer $token';
      }
      handler.next(options);
    },
    // A signed-in request refused with 401 means the session is over: sign out instead of showing errors everywhere
    onError: (error, handler) {
      final signedIn = error.requestOptions.headers.containsKey('Authorization');
      if (error.response?.statusCode == 401 && signedIn) ref.read(sessionEndedProvider.notifier).signal();
      handler.next(error);
    },
  ));
  return dio;
});

/// API error turned into a message that can be shown to the user as is (the API `title` is already English).
class ApiException implements Exception {
  ApiException(this.message, {this.statusCode, this.extensions = const {}});

  final String message;
  final int? statusCode;

  /// Extension fields of the ProblemDetails (e.g. `submissionId` on a 409), without the standard ones.
  final Map<String, dynamic> extensions;

  /// Id of the existing entry sent by the API with a 409 (BR-15); null when there is none.
  int? get submissionId {
    final v = extensions['submissionId'];
    if (v is num) return v.toInt();
    if (v is String) return int.tryParse(v);
    return null;
  }

  /// Standard ProblemDetails keys, not treated as extensions.
  static const _standardKeys = {'type', 'title', 'status', 'detail', 'instance', 'errors', 'traceId'};

  /// Reads the ProblemDetails of the API: field errors first, then "title".
  factory ApiException.from(Object error) {
    if (error is ApiException) return error;
    if (error is DioException) {
      final response = error.response;
      if (response == null) {
        return ApiException('Cannot reach the server. Check your connection and that the API is running.');
      }
      String? message;
      Object? data = response.data;
      // With ResponseType.bytes the error body is a byte array: try to decode it as JSON
      if (data is List<int>) {
        try {
          data = jsonDecode(utf8.decode(data));
        } catch (_) {
          data = null;
        }
      }
      final extensions = <String, dynamic>{};
      if (data is Map) {
        message = (data['title'] ?? data['detail'])?.toString();
        final errors = data['errors'];
        // The API's `title` is the business message (e.g. "Images must be 10 MB or smaller"), `errors` are the framework's field
        // errors, so field errors are only used when there is no title or it is the ASP.NET Core default
        final titleText = data['title']?.toString() ?? '';
        final isDefaultTitle = titleText.isEmpty || titleText.startsWith('One or more validation errors');
        if (isDefaultTitle && errors is Map && errors.isNotEmpty) {
          final first = errors.values.first;
          if (first is List && first.isNotEmpty) message = first.first.toString();
        }
        // Keep the extension fields so that a screen can use them (e.g. submissionId)
        data.forEach((k, v) {
          if (!_standardKeys.contains(k)) extensions[k.toString()] = v;
        });
      }
      return ApiException(message ?? 'Server error (${response.statusCode})',
          statusCode: response.statusCode, extensions: extensions);
    }
    return ApiException('Something went wrong: $error');
  }

  @override
  String toString() => message;
}

/// Wraps an API call: every error becomes an ApiException.
Future<T> guardApi<T>(Future<T> Function() call) async {
  try {
    return await call();
  } catch (e) {
    throw ApiException.from(e);
  }
}
