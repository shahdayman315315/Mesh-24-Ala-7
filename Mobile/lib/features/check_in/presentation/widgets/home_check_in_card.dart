import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_card.dart';
import '../../domain/entities/check_in_entity.dart';

/// Pure action card reflecting the check-in availability states on Home:
/// open, already submitted (waiting for next interval), or locked.
class HomeCheckInCard extends StatelessWidget {
  const HomeCheckInCard({
    super.key,
    required this.availability,
    required this.nextOpenLabel,
    required this.onStartCheckIn,
    required this.onViewResult,
  });

  final CheckInAvailabilityEntity availability;
  final String nextOpenLabel;
  final VoidCallback onStartCheckIn;
  final VoidCallback onViewResult;

  @override
  Widget build(BuildContext context) {
    if (availability.canSubmit) {
      return AppButton(
        label: "Start this week's check-in",
        onPressed: onStartCheckIn,
      );
    }

    if (availability.isAlreadySubmitted) {
      return AppCard(
        padding: EdgeInsets.all(AppSpacing.gutterMd.w),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(
                  Icons.check_circle_outline_rounded,
                  color: AppColors.decrease,
                  size: 20.sp,
                ),
                SizedBox(width: AppSpacing.gutterSm.w),
                Expanded(
                  child: Text(
                    "You've already checked in",
                    style: AppTextStyle.labelLg,
                  ),
                ),
              ],
            ),
            if (nextOpenLabel.isNotEmpty) ...[
              SizedBox(height: AppSpacing.gutterXs.h),
              Text(
                'Next check-in opens $nextOpenLabel.',
                style: AppTextStyle.bodyMd,
              ),
            ],
            SizedBox(height: AppSpacing.gutterMd.h),
            AppButton(label: 'View result', onPressed: onViewResult),
          ],
        ),
      );
    }

    return AppCard(
      padding: EdgeInsets.all(AppSpacing.gutterMd.w),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(
                Icons.lock_outline_rounded,
                color: AppColors.onSurfaceVariant,
                size: 20.sp,
              ),
              SizedBox(width: AppSpacing.gutterSm.w),
              Expanded(
                child: Text(
                  'Weekly check-in is locked',
                  style: AppTextStyle.labelLg,
                ),
              ),
            ],
          ),
          if (nextOpenLabel.isNotEmpty) ...[
            SizedBox(height: AppSpacing.gutterXs.h),
            Text(
              'Next check-in opens $nextOpenLabel.',
              style: AppTextStyle.bodyMd,
            ),
          ],
          SizedBox(height: AppSpacing.gutterMd.h),
          const AppButton(label: 'Check-in locked', onPressed: null),
        ],
      ),
    );
  }
}
