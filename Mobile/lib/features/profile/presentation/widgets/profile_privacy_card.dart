import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_card.dart';
import '../../domain/constants/profile_copy.dart';

/// Soft gold privacy callout card matching the Steady Profile design.
class ProfilePrivacyCard extends StatelessWidget {
  const ProfilePrivacyCard({super.key});

  @override
  Widget build(BuildContext context) {
    return AppCard(
      color: AppColors.accentSoft,
      borderColor: AppColors.outlineVariant,
      padding: EdgeInsets.all(AppSpacing.gutterMd.w),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Icon(
            Icons.lock_outline_rounded,
            size: 20.sp,
            color: AppColors.primary,
          ),
          SizedBox(width: AppSpacing.gutterMd.w),
          Expanded(
            child: Text(
              ProfileCopy.privacyNote,
              style: AppTextStyle.bodyMd.copyWith(color: AppColors.onSurface),
            ),
          ),
        ],
      ),
    );
  }
}
