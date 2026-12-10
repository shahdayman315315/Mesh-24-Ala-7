import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_text_style.dart';

enum AppToastType { info, success, error }

/// Calm, flat toast notification helper matching Steady's palette.
class AppToast {
  AppToast._();

  static void show(
    BuildContext context, {
    required String message,
    AppToastType type = AppToastType.info,
    Duration duration = const Duration(seconds: 3),
  }) {
    final (bgColor, borderColor, textColor, icon) = switch (type) {
      AppToastType.success => (
        AppColors.surfaceCard,
        AppColors.decrease,
        AppColors.decrease,
        Icons.check_circle_outline,
      ),
      AppToastType.error => (
        AppColors.increaseSoft,
        AppColors.increase,
        AppColors.increase,
        Icons.error_outline,
      ),
      AppToastType.info => (
        AppColors.surfaceCard,
        AppColors.outlineVariant,
        AppColors.onSurface,
        Icons.info_outline,
      ),
    };

    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(
        SnackBar(
          duration: duration,
          behavior: SnackBarBehavior.floating,
          elevation: 0,
          backgroundColor: bgColor,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(AppRadius.lg.r),
            side: BorderSide(color: borderColor, width: 1),
          ),
          content: Row(
            children: [
              Icon(icon, color: textColor, size: 20.sp),
              SizedBox(width: AppSpacing.gutterSm.w),
              Expanded(
                child: Text(
                  message,
                  style: AppTextStyle.labelMd.copyWith(color: textColor),
                ),
              ),
            ],
          ),
        ),
      );
  }

  static void showSuccess(BuildContext context, String message) =>
      show(context, message: message, type: AppToastType.success);

  static void showError(BuildContext context, String message) =>
      show(context, message: message, type: AppToastType.error);

  static void showInfo(BuildContext context, String message) =>
      show(context, message: message, type: AppToastType.info);
}
