import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/utils/app_validators.dart';

/// Live password requirements checklist driven by [AppConfig] password rules.
///
/// Reused on Create account (and any future Reset password form).
class PasswordRulesChecklist extends StatelessWidget {
  const PasswordRulesChecklist({
    super.key,
    required this.password,
    this.showErrors = false,
  });

  final String password;
  final bool showErrors;

  @override
  Widget build(BuildContext context) {
    final items = <({String label, bool met})>[
      (
        label: 'At least ${AppConfig.minPasswordLength} characters',
        met: AppValidators.hasMinLength(password),
      ),
      if (AppConfig.requirePasswordUppercase)
        (
          label: 'One uppercase letter (A–Z)',
          met: AppValidators.hasUppercase(password),
        ),
      if (AppConfig.requirePasswordLowercase)
        (
          label: 'One lowercase letter (a–z)',
          met: AppValidators.hasLowercase(password),
        ),
      if (AppConfig.requirePasswordDigit)
        (
          label: 'One number (0–9)',
          met: AppValidators.hasDigit(password),
        ),
      if (AppConfig.requirePasswordNonAlphanumeric)
        (
          label: 'One special character (!@#\$...)',
          met: AppValidators.hasNonAlphanumeric(password),
        ),
    ];

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        for (var i = 0; i < items.length; i++) ...[
          _RuleRow(
            label: items[i].label,
            met: items[i].met,
            showError: showErrors && !items[i].met,
          ),
          if (i < items.length - 1) SizedBox(height: AppSpacing.gutterXs.h),
        ],
      ],
    );
  }
}

class _RuleRow extends StatelessWidget {
  const _RuleRow({
    required this.label,
    required this.met,
    required this.showError,
  });

  final String label;
  final bool met;
  final bool showError;

  @override
  Widget build(BuildContext context) {
    final color = met
        ? AppColors.decrease
        : (showError ? AppColors.increase : AppColors.onSurfaceVariant);
    final icon = met
        ? Icons.check_circle_rounded
        : (showError
              ? Icons.cancel_rounded
              : Icons.radio_button_unchecked);
    return Row(
      children: [
        Icon(
          icon,
          size: 16.sp,
          color: color,
        ),
        SizedBox(width: AppSpacing.gutterXs.w),
        Expanded(
          child: Text(
            label,
            style: AppTextStyle.labelSm.copyWith(color: color),
          ),
        ),
      ],
    );
  }
}
