import 'package:equatable/equatable.dart';

import '../../domain/entities/user_entity.dart';

sealed class AuthState extends Equatable {
  const AuthState();

  @override
  List<Object?> get props => [];
}

final class AuthInitial extends AuthState {
  const AuthInitial();
}

final class AuthLoading extends AuthState {
  const AuthLoading();
}

final class AuthSuccess extends AuthState {
  const AuthSuccess({this.user, this.message});

  final UserEntity? user;
  final String? message;

  @override
  List<Object?> get props => [user, message];
}

final class AuthEmpty extends AuthState {
  const AuthEmpty({this.shouldShowOnboarding = false});

  final bool shouldShowOnboarding;

  @override
  List<Object?> get props => [shouldShowOnboarding];
}

final class AuthError extends AuthState {
  const AuthError(
    this.message, {
    this.fieldErrors = const {},
    this.detail,
    this.isEmailAlreadyRegistered = false,
  });

  final String message;
  final Map<String, List<String>> fieldErrors;
  final String? detail;
  final bool isEmailAlreadyRegistered;

  /// Case-insensitive lookup for a server validation error on [fieldName].
  String? fieldError(String fieldName) {
    final messages = fieldErrorMessages(fieldName);
    return messages.isEmpty ? null : messages.first;
  }

  /// Case-insensitive lookup returning ALL server validation errors for [fieldName].
  List<String> fieldErrorMessages(String fieldName) {
    final target = fieldName.toLowerCase();
    for (final entry in fieldErrors.entries) {
      if (entry.key.toLowerCase() == target && entry.value.isNotEmpty) {
        return entry.value;
      }
    }
    return const [];
  }

  /// Joined multi-line error text for [fieldName], or `null` if none.
  String? fieldErrorText(String fieldName) {
    final messages = fieldErrorMessages(fieldName);
    return messages.isEmpty ? null : messages.join('\n');
  }

  @override
  List<Object?> get props => [
    message,
    fieldErrors,
    detail,
    isEmailAlreadyRegistered,
  ];
}

final class ForgotPasswordCodeSent extends AuthState {
  const ForgotPasswordCodeSent({required this.email, this.isResend = false});

  final String email;
  final bool isResend;

  @override
  List<Object?> get props => [email, isResend];
}

final class ResetOtpVerified extends AuthState {
  const ResetOtpVerified();
}

final class PasswordResetSuccess extends AuthState {
  const PasswordResetSuccess();
}
