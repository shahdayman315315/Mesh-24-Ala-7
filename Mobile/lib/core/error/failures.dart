import 'package:equatable/equatable.dart';

/// Base failure representation across domain and data layers.
abstract class Failure extends Equatable {
  const Failure({required this.message, this.statusCode});

  final String message;
  final int? statusCode;

  @override
  List<Object?> get props => [message, statusCode];
}

class ServerFailure extends Failure {
  const ServerFailure({required super.message, super.statusCode});
}

class NetworkFailure extends Failure {
  const NetworkFailure({
    super.message = 'No internet connection. Please check your network.',
    super.statusCode,
  });
}

class TimeoutFailure extends Failure {
  const TimeoutFailure({
    super.message = 'The request timed out. Please try again.',
    super.statusCode,
  });
}

class UnauthorizedFailure extends Failure {
  const UnauthorizedFailure({
    super.message = 'Your session has expired. Please sign in again.',
    super.statusCode = 401,
  });
}

class ValidationFailure extends Failure {
  const ValidationFailure({
    required super.message,
    super.statusCode = 400,
    this.fieldErrors = const {},
    this.detail,
  });

  final Map<String, List<String>> fieldErrors;
  final String? detail;

  @override
  List<Object?> get props => [message, statusCode, fieldErrors, detail];
}

class EmailAlreadyRegisteredFailure extends Failure {
  const EmailAlreadyRegisteredFailure({
    super.message = 'This email is already registered',
    super.statusCode = 409,
  });
}

class CacheFailure extends Failure {
  const CacheFailure({
    super.message = 'Unable to access local data.',
    super.statusCode,
  });
}

class UnknownFailure extends Failure {
  const UnknownFailure({
    super.message = 'Something went wrong on our side. Please try again.',
    super.statusCode,
  });
}
