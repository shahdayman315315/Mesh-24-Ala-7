import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';
import '../theme/app_text_style.dart';

/// Custom slider matching Steady's weekly check-in mental fatigue slider.
class AppSlider extends StatelessWidget {
  const AppSlider({
    super.key,
    required this.value,
    required this.onChanged,
    this.min = 0,
    this.max = 10,
    this.unitLabel = 'out of 10',
    this.minLabel = 'Fresh',
    this.maxLabel = 'Exhausted',
  });

  final int value;
  final ValueChanged<int> onChanged;
  final int min;
  final int max;
  final String unitLabel;
  final String minLabel;
  final String maxLabel;

  @override
  Widget build(BuildContext context) {
    final divisions = max - min;

    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        Text('$value', style: AppTextStyle.displayLg),
        SizedBox(height: AppSpacing.gutterXs.h),
        Text(unitLabel, style: AppTextStyle.labelMd),
        SizedBox(height: AppSpacing.gutterMd.h),
        SliderTheme(
          data: SliderTheme.of(context).copyWith(
            trackHeight: 6.h,
            activeTrackColor: AppColors.primary,
            inactiveTrackColor: AppColors.accentSoft,
            thumbColor: AppColors.accent,
            overlayColor: AppColors.accent.withValues(alpha: 0.2),
            thumbShape: RoundSliderThumbShape(enabledThumbRadius: 12.r),
            tickMarkShape: const RoundSliderTickMarkShape(tickMarkRadius: 2),
            activeTickMarkColor: AppColors.primary.withValues(alpha: 0.35),
            inactiveTickMarkColor: AppColors.outlineVariant,
          ),
          child: Slider(
            value: value.clamp(min, max).toDouble(),
            min: min.toDouble(),
            max: max.toDouble(),
            divisions: divisions > 0 ? divisions : null,
            onChanged: (newValue) => onChanged(newValue.round()),
          ),
        ),
        Padding(
          padding: EdgeInsets.symmetric(horizontal: AppSpacing.gutterSm.w),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              Text(minLabel, style: AppTextStyle.labelSm),
              Text(maxLabel, style: AppTextStyle.labelSm),
            ],
          ),
        ),
      ],
    );
  }
}
