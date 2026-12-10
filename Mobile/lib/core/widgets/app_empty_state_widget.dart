import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_text_style.dart';
import 'app_button.dart';

/// Reusable empty/error state widget with soft icon circle, Lora title,
/// DM Sans description, and optional primary/secondary actions.
class AppEmptyStateWidget extends StatelessWidget {
  const AppEmptyStateWidget({
    super.key,
    required this.title,
    required this.description,
    this.icon = Icons.trending_up_rounded,
    this.iconBackgroundColor = AppColors.accentSoft,
    this.iconColor = AppColors.primary,
    this.primaryButtonLabel,
    this.onPrimaryPressed,
    this.secondaryButtonLabel,
    this.onSecondaryPressed,
  });

  final String title;
  final String description;
  final IconData icon;
  final Color iconBackgroundColor;
  final Color iconColor;
  final String? primaryButtonLabel;
  final VoidCallback? onPrimaryPressed;
  final String? secondaryButtonLabel;
  final VoidCallback? onSecondaryPressed;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Padding(
        padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: 96.w,
              height: 96.w,
              decoration: BoxDecoration(
                color: iconBackgroundColor,
                shape: BoxShape.circle,
                border: Border.all(
                  color: AppColors.outlineVariant,
                  width: 1.5,
                ),
              ),
              child: Icon(icon, size: 36.sp, color: iconColor),
            ),
            SizedBox(height: AppSpacing.gutterLg.h),
            Text(
              title,
              textAlign: TextAlign.center,
              style: AppTextStyle.headlineMd,
            ),
            SizedBox(height: AppSpacing.gutterSm.h),
            Text(
              description,
              textAlign: TextAlign.center,
              style: AppTextStyle.bodyMd,
            ),
            if (primaryButtonLabel != null && onPrimaryPressed != null) ...[
              SizedBox(height: AppSpacing.gutterLg.h),
              AppButton(
                label: primaryButtonLabel!,
                onPressed: onPrimaryPressed,
              ),
            ],
            if (secondaryButtonLabel != null && onSecondaryPressed != null) ...[
              SizedBox(height: AppSpacing.gutterSm.h),
              AppButton(
                label: secondaryButtonLabel!,
                variant: AppButtonVariant.outlined,
                onPressed: onSecondaryPressed,
              ),
            ],
          ],
        ),
      ),
    );
  }
}
