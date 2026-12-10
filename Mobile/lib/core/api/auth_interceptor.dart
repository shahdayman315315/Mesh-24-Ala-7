import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';

import '../../features/auth/data/models/auth_dtos.dart';
import '../storage/token_storage.dart';

/// Attaches Bearer access tokens and handles 401 token refresh with a lock
/// so parallel failing requests trigger only a single `/api/auth/refresh` call.
class AuthInterceptor extends Interceptor {
  AuthInterceptor({
    required Dio dio,
    required TokenStorage tokenStorage,
    this.onSessionExpired,
    // Named parameters cannot be private (`this._dio`, `this._tokenStorage`).
    // ignore: prefer_initializing_formals
  }) : _dio = dio,
       // ignore: prefer_initializing_formals
       _tokenStorage = tokenStorage;

  final Dio _dio;
  final TokenStorage _tokenStorage;
  final VoidCallback? onSessionExpired;

  Completer<String?>? _refreshCompleter;

  static const Set<String> _publicAuthPaths = {
    '/api/auth/register',
    '/api/auth/login',
    '/api/auth/refresh',
    '/api/auth/forgot-password',
    '/api/auth/verify-reset-otp',
    '/api/auth/reset-password',
  };

  static const Set<String> _noRefreshOn401Paths = {
    '/api/auth/register',
    '/api/auth/login',
    '/api/auth/refresh',
    '/api/auth/logout',
    '/api/auth/forgot-password',
    '/api/auth/verify-reset-otp',
    '/api/auth/reset-password',
  };

  @override
  Future<void> onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    if (options.extra['skipAuth'] == true || _matchesPath(options, _publicAuthPaths)) {
      handler.next(options);
      return;
    }

    final accessToken = await _tokenStorage.getAccessToken();
    if (accessToken != null && accessToken.isNotEmpty) {
      options.headers['Authorization'] = 'Bearer $accessToken';
    }
    handler.next(options);
  }

  @override
  Future<void> onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    final statusCode = err.response?.statusCode;
    final options = err.requestOptions;

    if (statusCode != 401 ||
        options.extra['skipAuth'] == true ||
        options.extra['_retried'] == true ||
        _matchesPath(options, _noRefreshOn401Paths)) {
      handler.next(err);
      return;
    }

    final newAccessToken = await _refreshAccessToken();
    if (newAccessToken == null || newAccessToken.isEmpty) {
      handler.next(err);
      return;
    }

    try {
      options.headers['Authorization'] = 'Bearer $newAccessToken';
      options.extra['_retried'] = true;
      final retryResponse = await _dio.fetch<dynamic>(options);
      handler.resolve(retryResponse);
    } on DioException catch (retryError) {
      handler.next(retryError);
    } catch (_) {
      handler.next(err);
    }
  }

  Future<String?> _refreshAccessToken() async {
    if (_refreshCompleter != null) {
      return _refreshCompleter!.future;
    }

    final completer = Completer<String?>();
    _refreshCompleter = completer;

    try {
      final tokens = await _tokenStorage.getTokens();
      if (tokens == null || tokens.isRefreshTokenExpired) {
        await _handleRefreshFailure();
        completer.complete(null);
        return null;
      }

      final response = await _dio.post<dynamic>(
        '/api/auth/refresh',
        data: {'refreshToken': tokens.refreshToken},
        options: Options(extra: {'skipAuth': true}),
      );

      final data = response.data;
      if (data is! Map<String, dynamic>) {
        await _handleRefreshFailure();
        completer.complete(null);
        return null;
      }

      final refreshed = AuthTokensDto.fromJson(data);
      if (refreshed.accessToken.isEmpty || refreshed.refreshToken.isEmpty) {
        await _handleRefreshFailure();
        completer.complete(null);
        return null;
      }

      await _tokenStorage.saveTokens(
        accessToken: refreshed.accessToken,
        accessTokenExpiresAtUtc: refreshed.accessTokenExpiresAtUtc,
        refreshToken: refreshed.refreshToken,
        refreshTokenExpiresAtUtc: refreshed.refreshTokenExpiresAtUtc,
      );

      completer.complete(refreshed.accessToken);
      return refreshed.accessToken;
    } catch (_) {
      await _handleRefreshFailure();
      completer.complete(null);
      return null;
    } finally {
      _refreshCompleter = null;
    }
  }

  Future<void> _handleRefreshFailure() async {
    await _tokenStorage.clear();
    onSessionExpired?.call();
  }

  bool _matchesPath(RequestOptions options, Set<String> paths) {
    final normalized = options.path.toLowerCase();
    for (final path in paths) {
      if (normalized == path || normalized.endsWith(path)) {
        return true;
      }
    }
    return false;
  }
}
