import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';

import 'api_exception.dart';
import 'failures.dart';

/// Maps [ApiException], [DioException], and unexpected errors into [Failure].
class ErrorHandler {
  ErrorHandler._();

  static const String _generic5xxMessage =
      'Something went wrong on our side. Please try again.';

  static Failure handle(Object error) {
    if (error is Failure) {
      return error;
    }

    if (error is ApiException) {
      return _mapApiException(error);
    }

    if (error is DioException) {
      return _handleDioException(error);
    }

    return const UnknownFailure();
  }

  static Failure _handleDioException(DioException error) {
    switch (error.type) {
      case DioExceptionType.connectionTimeout:
      case DioExceptionType.sendTimeout:
      case DioExceptionType.receiveTimeout:
      case DioExceptionType.transformTimeout:
        return const TimeoutFailure();
      case DioExceptionType.connectionError:
        return const NetworkFailure();
      case DioExceptionType.badCertificate:
        return const ServerFailure(
          message: 'Secure connection failed. Please try again.',
        );
      case DioExceptionType.cancel:
        return const UnknownFailure(message: 'Request was cancelled.');
      case DioExceptionType.badResponse:
        final apiException = ApiException.fromResponse(
          statusCode: error.response?.statusCode,
          data: error.response?.data,
        );
        return _mapApiException(apiException);
      case DioExceptionType.unknown:
        return const UnknownFailure();
    }
  }

  static Failure _mapApiException(ApiException exception) {
    final statusCode = exception.statusCode;

    if (kDebugMode &&
        (exception.traceId != null ||
            (statusCode == 409 && exception.detail != null))) {
      debugPrint(
        '[ApiError $statusCode] traceId=${exception.traceId ?? '-'}'
        '${statusCode == 409 && exception.detail != null ? ' detail=${exception.detail}' : ''}',
      );
    }

    if (statusCode == 409) {
      return const EmailAlreadyRegisteredFailure();
    }

    if (statusCode == 400 || statusCode == 422) {
      final firstFieldError = exception.fieldErrors.values
          .expand((messages) => messages)
          .firstOrNull;
      final detail = _nonEmpty(exception.detail);
      final title = _nonEmpty(exception.title);

      return ValidationFailure(
        message:
            firstFieldError ??
            detail ??
            title ??
            'Please check the entered information.',
        statusCode: statusCode,
        fieldErrors: exception.fieldErrors,
        detail: detail,
      );
    }

    if (statusCode == 401) {
      return const UnauthorizedFailure(
        message: 'Incorrect email or password',
        statusCode: 401,
      );
    }

    if (statusCode == 403) {
      return const UnauthorizedFailure(
        message: 'You do not have permission to perform this action.',
        statusCode: 403,
      );
    }

    if (statusCode == 423) {
      return const ServerFailure(
        message: 'Account is locked, try again later',
        statusCode: 423,
      );
    }

    if (statusCode == 429) {
      return ServerFailure(
        message:
            _nonEmpty(exception.detail) ??
            _nonEmpty(exception.title) ??
            'Too many requests. Please wait a moment and try again.',
        statusCode: 429,
      );
    }

    if (statusCode != null && statusCode >= 500) {
      return ServerFailure(
        message: _generic5xxMessage,
        statusCode: statusCode,
      );
    }

    if (statusCode == 404) {
      return ServerFailure(
        message:
            _nonEmpty(exception.detail) ??
            'The requested resource was not found.',
        statusCode: statusCode,
      );
    }

    return ServerFailure(
      message:
          _nonEmpty(exception.detail) ??
          'Something went wrong. Please try again.',
      statusCode: statusCode,
    );
  }

  static String? _nonEmpty(String? value) {
    if (value == null) return null;
    final trimmed = value.trim();
    return trimmed.isEmpty ? null : trimmed;
  }
}
