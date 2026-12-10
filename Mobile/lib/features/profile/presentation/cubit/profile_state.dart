import 'package:equatable/equatable.dart';

import '../../../../core/error/error_copy.dart';
import '../../domain/entities/user_profile_entity.dart';
import '../../domain/entities/work_profile_entity.dart';

sealed class ProfileState extends Equatable {
  const ProfileState();

  @override
  List<Object?> get props => [];
}

final class ProfileInitial extends ProfileState {
  const ProfileInitial();
}

final class ProfileLoading extends ProfileState {
  const ProfileLoading();
}

final class ProfileSuccess extends ProfileState {
  const ProfileSuccess(this.profile, {this.userProfile});

  final WorkProfileEntity profile;
  final UserProfileEntity? userProfile;

  @override
  List<Object?> get props => [profile, userProfile];
}

final class ProfileEmpty extends ProfileState {
  const ProfileEmpty({this.userProfile});

  final UserProfileEntity? userProfile;

  @override
  List<Object?> get props => [userProfile];
}

final class ProfileError extends ProfileState {
  const ProfileError(
    this.message, {
    this.errorType = AppErrorType.generic,
    this.fieldErrors = const {},
    this.detail,
  });

  final String message;
  final AppErrorType errorType;
  final Map<String, List<String>> fieldErrors;
  final String? detail;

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
  List<Object?> get props => [message, errorType, fieldErrors, detail];
}
