import 'package:flutter/material.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/widgets/app_empty_state_widget.dart';
import '../../domain/entities/check_in_entity.dart';

/// Displays non-open check-in states (already submitted or locked)
/// using Steady's centered empty/locked state style.
class CheckInStatusState extends StatelessWidget {
  const CheckInStatusState({
    super.key,
    required this.availability,
    required this.nextOpenLabel,
    required this.onViewResult,
    required this.onBackHome,
  });

  final CheckInAvailabilityEntity availability;
  final String nextOpenLabel;
  final VoidCallback onViewResult;
  final VoidCallback onBackHome;

  @override
  Widget build(BuildContext context) {
    if (availability.isAlreadySubmitted) {
      final dateText = nextOpenLabel.isNotEmpty
          ? 'Your next check-in opens on $nextOpenLabel.'
          : 'Your next check-in will open in ${AppConfig.checkInIntervalDays} days.';
      return AppEmptyStateWidget(
        icon: Icons.check_circle_outline_rounded,
        iconColor: AppColors.decrease,
        title: "You've already checked in",
        description: dateText,
        primaryButtonLabel: 'View result',
        onPrimaryPressed: onViewResult,
        secondaryButtonLabel: 'Back to home',
        onSecondaryPressed: onBackHome,
      );
    }

    final dateText = nextOpenLabel.isNotEmpty
        ? 'Your next check-in opens on $nextOpenLabel.'
        : 'Check-in is currently unavailable.';
    return AppEmptyStateWidget(
      icon: Icons.lock_outline_rounded,
      iconColor: AppColors.primary,
      title: 'Check-in is locked',
      description: dateText,
      primaryButtonLabel: 'Back to home',
      onPrimaryPressed: onBackHome,
    );
  }
}
