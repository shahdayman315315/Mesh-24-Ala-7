import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_card.dart';

/// Display-only note showing the user's baseline work hours from their profile.
class CheckInInfoNote extends StatelessWidget {
  const CheckInInfoNote({super.key, required this.workHoursPerDay});

  final num workHoursPerDay;

  @override
  Widget build(BuildContext context) {
    return AppCard(
      color: AppColors.accentSoft.withValues(alpha: 0.45),
      padding: EdgeInsets.all(AppSpacing.gutterMd.w),
      child: Row(
        children: [
          Container(
            width: 36.w,
            height: 36.w,
            decoration: BoxDecoration(
              color: AppColors.surfaceCard,
              shape: BoxShape.circle,
              border: Border.all(color: AppColors.outlineVariant, width: 1),
            ),
            child: Icon(
              Icons.schedule_rounded,
              size: 18.sp,
              color: AppColors.primary,
            ),
          ),
          SizedBox(width: AppSpacing.gutterMd.w),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Work hours: $workHoursPerDay hrs/day',
                  style: AppTextStyle.labelMd.copyWith(
                    fontWeight: FontWeight.w600,
                  ),
                ),
                SizedBox(height: AppSpacing.gutterXs.h),
                Text(
                  'Included automatically from your work profile.',
                  style: AppTextStyle.labelSm,
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}
