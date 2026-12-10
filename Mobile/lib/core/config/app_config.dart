/// Central application configuration.
///
/// Holds environment endpoints, check-in interval days,
/// and input/prediction constants in one place.
class AppConfig {
  AppConfig._();

  /// Official application display name.
  static const String appName = 'mesh 24/7';

  /// Base URL for backend API requests (never hardcode in datasources).
  static const String baseUrl = String.fromEnvironment(
    'API_BASE_URL',
    defaultValue: 'http://mesh24ala7.runasp.net',
  );

  /// Network timeouts.
  static const Duration connectTimeout = Duration(seconds: 15);
  static const Duration receiveTimeout = Duration(seconds: 15);
  static const Duration checkInSubmitReceiveTimeout = Duration(seconds: 120);

  /// Password validation rules (matching backend registration policy).
  static const int minPasswordLength = 6;
  static const bool requirePasswordUppercase = true;
  static const bool requirePasswordLowercase = true;
  static const bool requirePasswordDigit = true;
  static const bool requirePasswordNonAlphanumeric = true;

  /// Rolling interval in days before the next weekly check-in opens.
  static const int checkInIntervalDays = 7;

  /// Job level range (designation, confirmed 0..5).
  static const int jobLevelMin = 0;
  static const int jobLevelMax = 5;
  static const int defaultJobLevel = 2;

  /// Daily work hours range (workHoursPerDay).
  // TODO: team still needs to confirm the real product range.
  static const int workHoursMin = 1;
  static const int workHoursMax = 24;
  static const double defaultWorkHours = 7.0;
  static const int workHoursMaxDecimals = 2;

  /// Mental fatigue score range (unconfirmed, kept here for easy adjustment).
  static const int mentalFatigueMin = 0;
  static const int mentalFatigueMax = 10;
  static const int defaultMentalFatigue = 5;

  /// Resource allocation range (unconfirmed, kept here for easy adjustment).
  static const int resourceAllocationMin = 1;
  static const int resourceAllocationMax = 10;
  static const int defaultResourceAllocation = 5;
  static const int resourceAllocationChipsPerRow = 5;

  /// Temporary burn rate risk thresholds.
  static const double burnRateLowThreshold = 0.35;
  static const double burnRateHighThreshold = 0.60;

  /// Duration per step on the calculating screen.
  static const Duration calculatingStepDuration = Duration(milliseconds: 900);
}
