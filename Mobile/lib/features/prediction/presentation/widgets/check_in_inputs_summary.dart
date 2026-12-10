import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_card.dart';
import '../../domain/constants/prediction_copy.dart';

/// Compact summary of the check-in values submitted for this estimate.
class CheckInInputsSummary extends StatelessWidget {
  const CheckInInputsSummary({
    super.key,
    required this.mentalFatigue,
    required this.resourceAllocation,
  });

  final double? mentalFatigue;
  final int? resourceAllocation;

  @override
  Widget build(BuildContext context) {
    final fatigueText = mentalFatigue != null
        ? '${mentalFatigue == mentalFatigue!.roundToDouble() ? mentalFatigue!.toInt() : mentalFatigue!.toStringAsFixed(1)} / ${AppConfig.mentalFatigueMax}'
        : '--';
    final allocationText = resourceAllocation != null
        ? '$resourceAllocation / ${AppConfig.resourceAllocationMax}'
        : '--';

    return AppCard(
      padding: EdgeInsets.all(AppSpacing.gutterMd.w),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            PredictionCopy.submittedInputsTitle,
            style: AppTextStyle.labelLg,
          ),
          SizedBox(height: AppSpacing.gutterSm.h),
          Row(
            children: [
              Expanded(
                child: _InputMetricTile(
                  label: PredictionCopy.mentalFatigueLabel,
                  value: fatigueText,
                ),
              ),
              Container(
                width: 1,
                height: 36.h,
                color: AppColors.outlineVariant,
              ),
              Expanded(
                child: _InputMetricTile(
                  label: PredictionCopy.resourceAllocationLabel,
                  value: allocationText,
                  alignEnd: true,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _InputMetricTile extends StatelessWidget {
  const _InputMetricTile({
    required this.label,
    required this.value,
    this.alignEnd = false,
  });

  final String label;
  final String value;
  final bool alignEnd;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.only(
        left: alignEnd ? AppSpacing.gutterMd.w : 0,
        right: alignEnd ? 0 : AppSpacing.gutterMd.w,
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(label, style: AppTextStyle.labelSm),
          SizedBox(height: AppSpacing.gutterXs.h),
          Text(value, style: AppTextStyle.titleMd),
        ],
      ),
    );
  }
}
