import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';

/// Visual state for a single step on the calculating screen.
enum CalculatingStepStatus { pending, inProgress, done }

/// Single step row showing a status circle and step label.
class CalculatingStepItem extends StatelessWidget {
  const CalculatingStepItem({
    super.key,
    required this.label,
    required this.status,
  });

  final String label;
  final CalculatingStepStatus status;

  @override
  Widget build(BuildContext context) {
    final textColor = switch (status) {
      CalculatingStepStatus.done => AppColors.onSurface,
      CalculatingStepStatus.inProgress => AppColors.onSurface,
      CalculatingStepStatus.pending => AppColors.outline,
    };

    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        _StepStatusDot(status: status),
        SizedBox(width: AppSpacing.gutterMd.w),
        Flexible(
          child: Text(
            label,
            style: AppTextStyle.bodyMd.copyWith(color: textColor),
          ),
        ),
      ],
    );
  }
}

class _StepStatusDot extends StatelessWidget {
  const _StepStatusDot({required this.status});

  final CalculatingStepStatus status;

  @override
  Widget build(BuildContext context) {
    final Color fillColor = switch (status) {
      CalculatingStepStatus.done => AppColors.primary,
      CalculatingStepStatus.inProgress => AppColors.surfaceCard,
      CalculatingStepStatus.pending => Colors.transparent,
    };

    final Color borderColor = switch (status) {
      CalculatingStepStatus.done => AppColors.primary,
      CalculatingStepStatus.inProgress => AppColors.accent,
      CalculatingStepStatus.pending => AppColors.outlineVariant,
    };

    return AnimatedContainer(
      duration: const Duration(milliseconds: 200),
      width: 22.w,
      height: 22.w,
      decoration: BoxDecoration(
        color: fillColor,
        shape: BoxShape.circle,
        border: Border.all(
          color: borderColor,
          width: status == CalculatingStepStatus.inProgress ? 1.8 : 1.5,
        ),
      ),
      child: status == CalculatingStepStatus.done
          ? Icon(
              Icons.check_rounded,
              size: 14.sp,
              color: AppColors.surfaceWhite,
            )
          : null,
    );
  }
}
