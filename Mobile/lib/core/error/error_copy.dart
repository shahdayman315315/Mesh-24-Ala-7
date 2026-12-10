import 'package:flutter/material.dart';

import 'failures.dart';

/// User-facing error categories supported by [ErrorView] and inline error states.
enum AppErrorType {
  connection,
  generic;

  static AppErrorType fromFailure(Failure failure) {
    if (failure is NetworkFailure || failure is TimeoutFailure) {
      return AppErrorType.connection;
    }
    return AppErrorType.generic;
  }
}

/// Origin of an error routed to [ErrorView], used to determine "Try again"
/// and back-button navigation targets.
enum AppErrorSource { prediction, history, profile }

/// Route arguments passed to [AppRoutes.error].
class ErrorRouteArgs {
  const ErrorRouteArgs({
    this.errorType = AppErrorType.generic,
    this.source = AppErrorSource.prediction,
    this.mayHaveBeenReceived = false,
    this.submitStartedAtUtc,
  });

  final AppErrorType errorType;
  final AppErrorSource source;
  final bool mayHaveBeenReceived;
  final DateTime? submitStartedAtUtc;
}

/// Centralized user-facing copy for the Error screen and inline error states.
///
/// Never exposes raw exception messages or stack traces.
class ErrorCopy {
  ErrorCopy._();

  static const String tryAgainLabel = 'Try again';
  static const String backToHomeLabel = 'Back to home';
  static const String checkInMayHaveBeenReceivedTitle =
      'Your check-in may\nhave been received';
  static const String checkInMayHaveBeenReceivedMessage =
      'Connection was interrupted while waiting for your estimate. '
      'Your check-in may have been received—tap Try again to check before resubmitting.';

  static String appBarTitleForSource(AppErrorSource source) {
    return switch (source) {
      AppErrorSource.prediction => 'Your estimate',
      AppErrorSource.history => 'History',
      AppErrorSource.profile => 'Profile',
    };
  }

  static IconData iconForType(AppErrorType type) {
    return switch (type) {
      AppErrorType.connection => Icons.wifi_off_rounded,
      AppErrorType.generic => Icons.error_outline_rounded,
    };
  }

  static String titleFor({
    required AppErrorType type,
    required AppErrorSource source,
  }) {
    return switch ((type, source)) {
      (AppErrorType.connection, AppErrorSource.prediction) =>
        'No internet\nconnection',
      (AppErrorType.connection, AppErrorSource.history) =>
        'No internet\nconnection',
      (AppErrorType.connection, AppErrorSource.profile) =>
        'No internet\nconnection',
      (AppErrorType.generic, AppErrorSource.prediction) =>
        "We couldn't get\nyour estimate",
      (AppErrorType.generic, AppErrorSource.history) =>
        'Unable to load\nyour history',
      (AppErrorType.generic, AppErrorSource.profile) =>
        'Unable to load\nyour profile',
    };
  }

  static String messageFor({
    required AppErrorType type,
    required AppErrorSource source,
  }) {
    return switch ((type, source)) {
      (AppErrorType.connection, AppErrorSource.prediction) =>
        "Please check your connection and try again. Your check-in is saved, so you won't lose it.",
      (AppErrorType.connection, _) =>
        'Please check your connection and try again.',
      (AppErrorType.generic, AppErrorSource.prediction) =>
        "Something went wrong on our side. Your check-in is saved, so you won't lose it.",
      (AppErrorType.generic, _) =>
        'Something went wrong on our side. Please try again.',
    };
  }
}
