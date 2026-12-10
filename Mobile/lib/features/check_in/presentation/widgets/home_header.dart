import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';

/// Pure header widget displaying greeting, user name, and initial avatar badge.
class HomeHeader extends StatelessWidget {
  const HomeHeader({
    super.key,
    required this.greeting,
    required this.displayName,
    required this.initial,
    this.onAvatarTap,
  });

  final String greeting;
  final String displayName;
  final String initial;
  final VoidCallback? onAvatarTap;

  @override
  Widget build(BuildContext context) {
    return Row(
      crossAxisAlignment: CrossAxisAlignment.center,
      children: [
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(greeting, style: AppTextStyle.bodyMd),
              SizedBox(height: AppSpacing.gutterXs.h),
              Text(
                displayName,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: AppTextStyle.displayLgMobile,
              ),
            ],
          ),
        ),
        SizedBox(width: AppSpacing.gutterMd.w),
        Material(
          color: AppColors.accentSoft,
          shape: const CircleBorder(),
          child: InkWell(
            onTap: onAvatarTap,
            customBorder: const CircleBorder(),
            child: SizedBox(
              width: 48.w,
              height: 48.w,
              child: Center(
                child: Text(
                  initial,
                  style: AppTextStyle.titleMd.copyWith(color: AppColors.primary),
                ),
              ),
            ),
          ),
        ),
      ],
    );
  }
}
