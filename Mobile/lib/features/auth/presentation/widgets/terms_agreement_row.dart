import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';

/// Terms and Privacy Policy agreement checkbox row with optional error text.
class TermsAgreementRow extends StatelessWidget {
  const TermsAgreementRow({
    super.key,
    required this.agreed,
    required this.onChanged,
    this.enabled = true,
    this.errorText,
  });

  final bool agreed;
  final ValueChanged<bool> onChanged;
  final bool enabled;
  final String? errorText;

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      mainAxisSize: MainAxisSize.min,
      children: [
        InkWell(
          onTap: enabled ? () => onChanged(!agreed) : null,
          borderRadius: BorderRadius.circular(AppRadius.sm.r),
          child: Padding(
            padding: EdgeInsets.symmetric(vertical: AppSpacing.gutterXs.h),
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.center,
              children: [
                AnimatedContainer(
                  duration: const Duration(milliseconds: 150),
                  width: 20.w,
                  height: 20.w,
                  decoration: BoxDecoration(
                    color: agreed ? AppColors.primary : AppColors.surfaceCard,
                    borderRadius: BorderRadius.circular(6.r),
                    border: Border.all(
                      color: errorText != null && !agreed
                          ? AppColors.increase
                          : (agreed
                                ? AppColors.primary
                                : AppColors.outlineVariant),
                      width: 1.5,
                    ),
                  ),
                  child: agreed
                      ? Icon(
                          Icons.check_rounded,
                          size: 14.sp,
                          color: AppColors.onPrimary,
                        )
                      : null,
                ),
                SizedBox(width: AppSpacing.gutterSm.w),
                Expanded(
                  child: Text.rich(
                    TextSpan(
                      style: AppTextStyle.bodyMd,
                      children: [
                        const TextSpan(text: 'I agree to the '),
                        TextSpan(
                          text: 'Terms',
                          style: AppTextStyle.bodyMd.copyWith(
                            color: AppColors.onSurface,
                            decoration: TextDecoration.underline,
                          ),
                        ),
                        const TextSpan(text: ' and '),
                        TextSpan(
                          text: 'Privacy Policy',
                          style: AppTextStyle.bodyMd.copyWith(
                            color: AppColors.onSurface,
                            decoration: TextDecoration.underline,
                          ),
                        ),
                        const TextSpan(text: '.'),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
        if (errorText != null) ...[
          SizedBox(height: AppSpacing.gutterXs.h),
          Text(
            errorText!,
            style: AppTextStyle.labelSm.copyWith(color: AppColors.increase),
          ),
        ],
      ],
    );
  }
}
