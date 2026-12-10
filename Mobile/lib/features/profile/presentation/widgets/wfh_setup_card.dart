import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_card.dart';

/// Pure toggle card for indicating whether the user has a WFH setup.
class WfhSetupCard extends StatelessWidget {
  const WfhSetupCard({
    super.key,
    required this.value,
    required this.onChanged,
  });

  final bool value;
  final ValueChanged<bool> onChanged;

  @override
  Widget build(BuildContext context) {
    return AppCard(
      borderRadius: AppRadius.lg,
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  'Work-from-home setup',
                  style: AppTextStyle.labelMd.copyWith(
                    color: AppColors.onSurface,
                  ),
                ),
                SizedBox(height: AppSpacing.gutterXs.h),
                Text(
                  'Your company provides home equipment',
                  style: AppTextStyle.bodyMd,
                ),
              ],
            ),
          ),
          SizedBox(width: AppSpacing.gutterMd.w),
          Switch(
            value: value,
            onChanged: onChanged,
            activeThumbColor: AppColors.accentSoft,
            activeTrackColor: AppColors.primary,
            inactiveThumbColor: AppColors.surfaceCard,
            inactiveTrackColor: AppColors.outlineVariant,
            trackOutlineColor: WidgetStateProperty.all(Colors.transparent),
          ),
        ],
      ),
    );
  }
}
