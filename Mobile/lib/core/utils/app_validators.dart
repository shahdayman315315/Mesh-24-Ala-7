import '../config/app_config.dart';

/// Reusable form field validators kept outside UI widgets.
class AppValidators {
  AppValidators._();

  static int get minPasswordLength => AppConfig.minPasswordLength;

  static final RegExp _emailRegex = RegExp(
    r'^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$',
  );
  static final RegExp _uppercaseRegex = RegExp(r'[A-Z]');
  static final RegExp _lowercaseRegex = RegExp(r'[a-z]');
  static final RegExp _nonAlphanumericRegex = RegExp(r'[^a-zA-Z0-9]');
  static final RegExp _digitRegex = RegExp(r'[0-9]');

  static bool hasMinLength(String value) => value.length >= minPasswordLength;

  static bool hasUppercase(String value) => _uppercaseRegex.hasMatch(value);

  static bool hasLowercase(String value) => _lowercaseRegex.hasMatch(value);

  static bool hasNonAlphanumeric(String value) =>
      _nonAlphanumericRegex.hasMatch(value);

  static bool hasDigit(String value) => _digitRegex.hasMatch(value);

  static bool isStrongPassword(String value) {
    if (!hasMinLength(value)) return false;
    if (AppConfig.requirePasswordUppercase && !hasUppercase(value)) {
      return false;
    }
    if (AppConfig.requirePasswordLowercase && !hasLowercase(value)) {
      return false;
    }
    if (AppConfig.requirePasswordNonAlphanumeric &&
        !hasNonAlphanumeric(value)) {
      return false;
    }
    if (AppConfig.requirePasswordDigit && !hasDigit(value)) return false;
    return true;
  }

  static String? strongPassword(String? value) {
    final text = value ?? '';
    if (text.isEmpty) {
      return 'Enter your password.';
    }
    if (!hasMinLength(text)) {
      return 'Use at least $minPasswordLength characters.';
    }
    if (AppConfig.requirePasswordUppercase && !hasUppercase(text)) {
      return 'Include at least one uppercase letter.';
    }
    if (AppConfig.requirePasswordLowercase && !hasLowercase(text)) {
      return 'Include at least one lowercase letter.';
    }
    if (AppConfig.requirePasswordNonAlphanumeric &&
        !hasNonAlphanumeric(text)) {
      return 'Include at least one special character.';
    }
    if (AppConfig.requirePasswordDigit && !hasDigit(text)) {
      return 'Include at least one digit.';
    }
    return null;
  }

  static String? fullName(String? value) {
    final trimmed = value?.trim() ?? '';
    if (trimmed.isEmpty) {
      return 'Enter your full name.';
    }
    if (trimmed.length < 2) {
      return 'Enter at least 2 characters.';
    }
    return null;
  }

  static String? email(String? value) {
    final trimmed = value?.trim() ?? '';
    if (trimmed.isEmpty) {
      return 'Enter your work email.';
    }
    if (!_emailRegex.hasMatch(trimmed)) {
      return 'Enter a valid email address.';
    }
    return null;
  }

  static String? password(String? value) {
    final text = value ?? '';
    if (text.isEmpty) {
      return 'Enter your password.';
    }
    if (text.length < minPasswordLength) {
      return 'Use at least $minPasswordLength characters.';
    }
    return null;
  }

  static String? confirmPassword(String? value, String originalPassword) {
    final text = value ?? '';
    if (text.isEmpty) {
      return 'Confirm your password.';
    }
    if (text != originalPassword) {
      return 'Passwords do not match.';
    }
    return null;
  }

  static final RegExp _otpRegex = RegExp(r'^\d{6}$');

  static String? otp(String? value) {
    final trimmed = value?.trim() ?? '';
    if (trimmed.isEmpty) {
      return 'Enter the 6-digit verification code.';
    }
    if (!_otpRegex.hasMatch(trimmed)) {
      return 'Enter a valid 6-digit code.';
    }
    return null;
  }

  static String? jobLevel(int? value) {
    if (value == null) {
      return 'Select your job level.';
    }
    if (value < AppConfig.jobLevelMin || value > AppConfig.jobLevelMax) {
      return 'Job level must be between ${AppConfig.jobLevelMin} and ${AppConfig.jobLevelMax}.';
    }
    return null;
  }

  static final RegExp _workHoursDecimalRegex = RegExp(
    r'^\d+(?:\.\d{1,2})?$',
  );

  static String? workHours(double? value) {
    if (value == null) {
      return 'Enter your daily work hours.';
    }
    if (value < AppConfig.workHoursMin || value > AppConfig.workHoursMax) {
      return 'Work hours must be between ${AppConfig.workHoursMin} and ${AppConfig.workHoursMax}.';
    }
    final formatted = value.toString();
    final dotIndex = formatted.indexOf('.');
    if (dotIndex != -1 &&
        formatted.length - dotIndex - 1 > AppConfig.workHoursMaxDecimals) {
      return 'Use at most ${AppConfig.workHoursMaxDecimals} decimal places.';
    }
    return null;
  }

  static String? workHoursText(String? raw) {
    final trimmed = raw?.trim() ?? '';
    if (trimmed.isEmpty) {
      return 'Enter your daily work hours.';
    }
    if (!_workHoursDecimalRegex.hasMatch(trimmed)) {
      final parsed = double.tryParse(trimmed);
      if (parsed == null) {
        return 'Enter a valid number.';
      }
      return 'Use at most ${AppConfig.workHoursMaxDecimals} decimal places.';
    }
    final value = double.tryParse(trimmed);
    if (value == null) {
      return 'Enter a valid number.';
    }
    if (value < AppConfig.workHoursMin || value > AppConfig.workHoursMax) {
      return 'Work hours must be between ${AppConfig.workHoursMin} and ${AppConfig.workHoursMax}.';
    }
    return null;
  }
}
