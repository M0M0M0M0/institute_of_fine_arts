import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../core/api_client.dart';
import '../../core/push.dart';
import '../../core/token_storage.dart';

// ---------------- Model ----------------

/// Role, same values as the API enum Role (sent as "Student", "Staff", "Teacher"...).
/// Staff run the institute (awards, exhibitions) and do not grade; teachers grade.
enum Role { admin, staff, teacher, student }

Role roleFromJson(String value) =>
    Role.values.firstWhere((r) => r.name.toLowerCase() == value.toLowerCase());

/// The signed-in user.
class AppUser {
  const AppUser({
    required this.accountId,
    required this.username,
    required this.fullName,
    required this.role,
    this.email,
    this.code,
    this.className,
    this.position,
  });

  final int accountId;
  final String username;
  final String fullName;
  final Role role;

  /// Optional profile fields from `GET /api/auth/me` (null when the API does not send them).
  final String? email;

  /// Student code or staff code.
  final String? code;

  /// Class name (students).
  final String? className;

  /// Position / job title (staff).
  final String? position;

  /// Given name for greetings ("Good morning, Linh"): last word of the full name (Vietnamese name order).
  String get firstName => fullName.trim().split(RegExp(r'\s+')).last;

  factory AppUser.fromJson(Map<String, dynamic> json) => AppUser(
        accountId: json['accountId'] as int,
        username: json['username'] as String,
        fullName: json['fullName'] as String,
        role: roleFromJson(json['role'] as String),
        email: json['email'] as String?,
        code: json['code'] as String?,
        className: json['className'] as String?,
        position: json['position'] as String?,
      );
}

// ---------------- Repository: authentication calls ----------------

class AuthRepository {
  AuthRepository(this._dio, this._storage);

  final Dio _dio;
  final TokenStorage _storage;

  /// POST /api/auth/login: stores the token, returns the user.
  Future<AppUser> login(String username, String password) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>(
          '/api/auth/login',
          data: {'username': username, 'password': password},
        );
        final body = res.data!;
        await _storage.write(body['token'] as String);
        return AppUser.fromJson(body['user'] as Map<String, dynamic>);
      });

  /// POST /api/auth/forgot-password: the API e-mails a link to the website and answers the same text for any account.
  Future<String> forgotPassword(String userNameOrEmail) => guardApi(() async {
        final res = await _dio.post<Map<String, dynamic>>(
          '/api/auth/forgot-password',
          data: {'userNameOrEmail': userNameOrEmail},
        );
        return res.data!['message'] as String;
      });

  /// True when the last [restore] found a saved session that the server refused (401).
  bool restoreRefused = false;

  /// Restores the session when the app opens: with a token, /api/auth/me tells whether it is still valid.
  Future<AppUser?> restore() async {
    restoreRefused = false;
    final token = await _storage.read();
    if (token == null) return null;
    try {
      final res = await _dio.get<Map<String, dynamic>>('/api/auth/me');
      return AppUser.fromJson(res.data!);
    } on DioException catch (e) {
      // Token expired / account locked: delete the token. Network error: treated as signed out, token kept.
      if (e.response?.statusCode == 401) {
        restoreRefused = true;
        await _storage.clear();
      }
      return null;
    }
  }

  Future<void> logout() => _storage.clear();
}

final authRepositoryProvider = Provider<AuthRepository>(
  (ref) => AuthRepository(ref.watch(dioProvider), ref.watch(tokenStorageProvider)),
);

// ---------------- Controller: sign-in state of the whole app ----------------

/// null = signed out. The router listens to this provider.
final authControllerProvider =
    AsyncNotifierProvider<AuthController, AppUser?>(AuthController.new);

class AuthController extends AsyncNotifier<AppUser?> {
  @override
  Future<AppUser?> build() async {
    // The server ended the session while the app was open (account locked, role or password changed)
    ref.listen(sessionEndedProvider, (_, _) => _sessionEnded());
    final repo = ref.read(authRepositoryProvider);
    final user = await repo.restore();
    // The saved session was refused: this phone must not keep getting the previous user's pushes
    if (user == null && repo.restoreRefused) await ref.read(pushProvider).sessionEnded();
    return user;
  }

  Future<void> _sessionEnded() async {
    if (currentUserOf(state) == null) return;
    await ref.read(pushProvider).sessionEnded();
    await ref.read(authRepositoryProvider).logout();
    state = const AsyncData(null);
  }

  Future<void> login(String username, String password) async {
    state = const AsyncLoading();
    state = await AsyncValue.guard(
      () => ref.read(authRepositoryProvider).login(username, password),
    );
  }

  Future<void> logout() async {
    // While the session still works: this phone stops getting the user's push notifications
    await ref.read(pushProvider).signingOut();
    await ref.read(authRepositoryProvider).logout();
    state = const AsyncData(null);
  }
}

/// The current user (null when signed out, loading or failed).
AppUser? currentUserOf(AsyncValue<AppUser?> auth) => switch (auth) {
      AsyncData(:final value) => value,
      _ => null,
    };
