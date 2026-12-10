import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';

import '../config/app_config.dart';
import 'api_consumer.dart';
import 'auth_interceptor.dart';

/// [ApiConsumer] implementation backed by [Dio].
class DioConsumer implements ApiConsumer {
  DioConsumer(this._dio, {AuthInterceptor? authInterceptor}) {
    _dio.options = BaseOptions(
      baseUrl: AppConfig.baseUrl,
      connectTimeout: AppConfig.connectTimeout,
      receiveTimeout: AppConfig.receiveTimeout,
      headers: const {
        'Content-Type': 'application/json',
        'Accept': 'application/json',
      },
    );

    if (authInterceptor != null) {
      _dio.interceptors.add(authInterceptor);
    }

    if (kDebugMode) {
      _dio.interceptors.add(_RedactedLogInterceptor());
    }
  }

  final Dio _dio;

  @override
  Future<dynamic> get(
    String path, {
    Map<String, dynamic>? queryParameters,
    Map<String, String>? headers,
  }) async {
    final response = await _dio.get<dynamic>(
      path,
      queryParameters: queryParameters,
      options: headers != null ? Options(headers: headers) : null,
    );
    return response.data;
  }

  @override
  Future<dynamic> post(
    String path, {
    Object? data,
    Map<String, dynamic>? queryParameters,
    Map<String, String>? headers,
    Duration? receiveTimeout,
  }) async {
    final hasOptions = headers != null || receiveTimeout != null;
    final response = await _dio.post<dynamic>(
      path,
      data: data,
      queryParameters: queryParameters,
      options: hasOptions
          ? Options(headers: headers, receiveTimeout: receiveTimeout)
          : null,
    );
    return response.data;
  }

  @override
  Future<dynamic> put(
    String path, {
    Object? data,
    Map<String, dynamic>? queryParameters,
    Map<String, String>? headers,
  }) async {
    final response = await _dio.put<dynamic>(
      path,
      data: data,
      queryParameters: queryParameters,
      options: headers != null ? Options(headers: headers) : null,
    );
    return response.data;
  }

  @override
  Future<dynamic> patch(
    String path, {
    Object? data,
    Map<String, dynamic>? queryParameters,
    Map<String, String>? headers,
  }) async {
    final response = await _dio.patch<dynamic>(
      path,
      data: data,
      queryParameters: queryParameters,
      options: headers != null ? Options(headers: headers) : null,
    );
    return response.data;
  }

  @override
  Future<dynamic> delete(
    String path, {
    Object? data,
    Map<String, dynamic>? queryParameters,
    Map<String, String>? headers,
  }) async {
    final response = await _dio.delete<dynamic>(
      path,
      data: data,
      queryParameters: queryParameters,
      options: headers != null ? Options(headers: headers) : null,
    );
    return response.data;
  }
}

/// Logs HTTP requests/responses in debug mode while omitting bodies for
/// sensitive OTP/password-reset endpoints so secrets are never printed.
class _RedactedLogInterceptor extends Interceptor {
  _RedactedLogInterceptor()
    : _delegate = LogInterceptor(
        requestBody: true,
        responseBody: true,
        requestHeader: false,
        responseHeader: false,
      );

  final LogInterceptor _delegate;

  static const Set<String> _sensitivePaths = {
    '/api/auth/verify-reset-otp',
    '/api/auth/reset-password',
  };

  bool _isSensitive(RequestOptions options) {
    final normalized = options.path.toLowerCase();
    for (final path in _sensitivePaths) {
      if (normalized == path || normalized.endsWith(path)) {
        return true;
      }
    }
    return false;
  }

  @override
  void onRequest(RequestOptions options, RequestInterceptorHandler handler) {
    if (_isSensitive(options)) {
      handler.next(options);
      return;
    }
    _delegate.onRequest(options, handler);
  }

  @override
  void onResponse(
    Response<dynamic> response,
    ResponseInterceptorHandler handler,
  ) {
    _delegate.onResponse(response, handler);
  }

  @override
  void onError(DioException err, ErrorInterceptorHandler handler) {
    _delegate.onError(err, handler);
  }
}
