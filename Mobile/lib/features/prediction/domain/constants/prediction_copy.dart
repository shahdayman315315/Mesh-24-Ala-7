import '../entities/prediction_entity.dart';

/// Centralized user-facing copy and wording rules for predictions.
///
/// All factor explanations use "contributes to", "pushes up", or "pulls down"
/// and never imply causation.
class PredictionCopy {
  PredictionCopy._();

  static const String screenTitle = 'Your estimate';
  static const String modelEstimatePrefix = 'Model estimate';
  static const String whatContributedTitle = 'What contributed';
  static const String submittedInputsTitle = 'Your check-in inputs';
  static const String mentalFatigueLabel = 'Mental fatigue';
  static const String resourceAllocationLabel = 'Resource allocation';
  static const String backToHomeLabel = 'Back to home';
  static const String viewHistoryLabel = 'View history';
  static const String tryAgainLabel = 'Try again';

  static const String directionIncreases = 'Increases';
  static const String directionDecreases = 'Decreases';

  static const String disclaimerText =
      'A model estimate, not a diagnosis. It shows how each factor contributed to your estimate.';

  static const String emptyTitle = 'No estimate yet';
  static const String emptyDescription =
      'Complete your weekly check-in to see your burn rate estimate and what contributed to it.';
  static const String errorTitle = 'Unable to load your estimate';

  static String messageForLevel(BurnRateLevel level) {
    return switch (level) {
      BurnRateLevel.low =>
        'Your estimate is in a low range right now. Keep protecting your recovery and steady pace.',
      BurnRateLevel.moderate =>
        'Your estimate is in a moderate range. A few small adjustments to workload or rest may help.',
      BurnRateLevel.high =>
        'Your estimate is in a higher range this week. Consider easing your load and making time to recover.',
    };
  }

  static String directionLabel(bool isIncrease) {
    return isIncrease ? directionIncreases : directionDecreases;
  }

  static String mentalFatigueExplanation(double contribution) {
    if (contribution >= 0.08) {
      return 'Your fatigue score pushed up the estimate the most.';
    }
    if (contribution >= 0) {
      return 'Your fatigue score contributed modestly upward to the estimate.';
    }
    return 'Your lower fatigue score pulled down the estimate.';
  }

  static String resourceAllocationExplanation(double contribution) {
    if (contribution >= 0.06) {
      return 'A fuller project load pushed up the estimate.';
    }
    if (contribution >= 0) {
      return 'Your project load contributed slightly upward to the estimate.';
    }
    return 'A lighter project load pulled down the estimate.';
  }

  static String workHoursExplanation(double contribution) {
    if (contribution >= 0) {
      return 'Longer daily hours pushed up the estimate slightly.';
    }
    return 'Balanced daily hours pulled down the estimate slightly.';
  }

  static String wfhExplanation(double contribution) {
    if (contribution < 0) {
      return 'Having a home setup pulled down the estimate slightly.';
    }
    return 'Working without a home setup pushed up the estimate slightly.';
  }

  static String companyTypeExplanation(double contribution) {
    if (contribution < 0) {
      return 'Your work profile baseline pulled down the estimate slightly.';
    }
    return 'Your work profile baseline contributed slightly upward to the estimate.';
  }
}
