import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_button.dart';

/// Pure UI widget for the full-screen Error state matching `screens/error state.png`.
class ErrorStateWidget extends StatelessWidget {
  const ErrorStateWidget({
    super.key,
    required this.icon,
    required this.title,
    required this.message,
    required this.tryAgainLabel,
    required this.onTryAgain,
    required this.backToHomeLabel,
    required this.onBackToHome,
    this.isTryingAgain = false,
  });

  final IconData icon;
  final String title;
  final String message;
  final String tryAgainLabel;
  final VoidCallback onTryAgain;
  final String backToHomeLabel;
  final VoidCallback onBackToHome;
  final bool isTryingAgain;

  @override
  Widget build(BuildContext context) {
    return LayoutBuilder(
      builder: (context, constraints) {
        return SingleChildScrollView(
          padding: EdgeInsets.symmetric(
            horizontal: AppSpacing.pageMargin.w,
            vertical: AppSpacing.gutterLg.h,
          ),
          child: ConstrainedBox(
            constraints: BoxConstraints(
              minHeight:
                  (constraints.maxHeight - (AppSpacing.gutterLg.h * 2)).clamp(
                0,
                double.infinity,
              ),
            ),
            child: IntrinsicHeight(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  const Spacer(flex: 3),
                  Center(
                    child: Container(
                      width: 96.w,
                      height: 96.w,
                      decoration: const BoxDecoration(
                        color: AppColors.increaseSoft,
                        shape: BoxShape.circle,
                      ),
                      child: Icon(
                        icon,
                        size: 36.sp,
                        color: AppColors.increase,
                      ),
                    ),
                  ),
                  SizedBox(height: AppSpacing.gutterLg.h),
                  Text(
                    title,
                    textAlign: TextAlign.center,
                    style: AppTextStyle.headlineLg,
                  ),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  Text(
                    message,
                    textAlign: TextAlign.center,
                    style: AppTextStyle.bodyMd,
                  ),
                  const Spacer(flex: 4),
                  SizedBox(height: AppSpacing.gutterLg.h),
                  AppButton(
                    label: tryAgainLabel,
                    isLoading: isTryingAgain,
                    onPressed: isTryingAgain ? null : onTryAgain,
                  ),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  AppButton(
                    label: backToHomeLabel,
                    variant: AppButtonVariant.outlined,
                    onPressed: onBackToHome,
                  ),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}
