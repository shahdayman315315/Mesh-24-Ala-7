import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_card.dart';

/// Pure stepper widget for selecting daily work hours within configured bounds.
class WorkHoursStepper extends StatelessWidget {
  const WorkHoursStepper({
    super.key,
    required this.value,
    required this.min,
    required this.max,
    required this.onChanged,
  });

  final int value;
  final int min;
  final int max;
  final ValueChanged<int> onChanged;

  @override
  Widget build(BuildContext context) {
    final canDecrement = value > min;
    final canIncrement = value < max;

    return AppCard(
      padding: EdgeInsets.symmetric(
        horizontal: AppSpacing.gutterMd.w,
        vertical: AppSpacing.gutterSm.h,
      ),
      borderRadius: AppRadius.lg,
      child: Row(
        mainAxisAlignment: MainAxisAlignment.spaceBetween,
        children: [
          _StepperCircleButton(
            icon: Icons.remove,
            isPrimary: false,
            onPressed: canDecrement ? () => onChanged(value - 1) : null,
          ),
          Row(
            crossAxisAlignment: CrossAxisAlignment.baseline,
            textBaseline: TextBaseline.alphabetic,
            children: [
              Text(
                '$value',
                style: AppTextStyle.headlineLg.copyWith(
                  color: AppColors.onSurface,
                ),
              ),
              SizedBox(width: AppSpacing.gutterSm.w),
              Text('hours', style: AppTextStyle.bodyMd),
            ],
          ),
          _StepperCircleButton(
            icon: Icons.add,
            isPrimary: true,
            onPressed: canIncrement ? () => onChanged(value + 1) : null,
          ),
        ],
      ),
    );
  }
}

class _StepperCircleButton extends StatelessWidget {
  const _StepperCircleButton({
    required this.icon,
    required this.isPrimary,
    required this.onPressed,
  });

  final IconData icon;
  final bool isPrimary;
  final VoidCallback? onPressed;

  @override
  Widget build(BuildContext context) {
    final isEnabled = onPressed != null;
    final backgroundColor = isPrimary
        ? (isEnabled ? AppColors.primary : AppColors.navyMuted)
        : AppColors.surfaceCard;
    final iconColor = isPrimary
        ? (isEnabled ? AppColors.onPrimary : AppColors.onSurfaceVariant)
        : (isEnabled ? AppColors.onSurface : AppColors.outline);

    return Material(
      color: backgroundColor,
      shape: CircleBorder(
        side: isPrimary
            ? BorderSide.none
            : const BorderSide(color: AppColors.outlineVariant, width: 1),
      ),
      child: InkWell(
        onTap: onPressed,
        customBorder: const CircleBorder(),
        child: SizedBox(
          width: 40.w,
          height: 40.w,
          child: Icon(icon, size: 18.sp, color: iconColor),
        ),
      ),
    );
  }
}
