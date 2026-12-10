import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../domain/constants/prediction_copy.dart';
import '../../domain/entities/prediction_entity.dart';

/// Displays a single SHAP contribution row with factor name, signed value,
/// direction label, relative bar, and plain-language explanation.
class ShapFactorRow extends StatelessWidget {
  const ShapFactorRow({
    super.key,
    required this.factor,
    required this.maxAbsContribution,
  });

  final ShapFactorEntity factor;
  final double maxAbsContribution;

  @override
  Widget build(BuildContext context) {
    final isIncrease = factor.isIncrease;
    final valueColor = isIncrease ? AppColors.increase : AppColors.decrease;
    final barColor = isIncrease ? AppColors.primary : AppColors.decrease;
    final prefix = factor.contribution >= 0 ? '+' : '';
    final formattedValue = '$prefix${factor.contribution.toStringAsFixed(2)}';
    final directionText = PredictionCopy.directionLabel(isIncrease);
    final ratio = maxAbsContribution > 0
        ? (factor.contribution.abs() / maxAbsContribution).clamp(0.08, 1.0)
        : 0.08;

    return Padding(
      padding: EdgeInsets.symmetric(vertical: AppSpacing.gutterMd.h),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  factor.featureName,
                  style: AppTextStyle.labelMd,
                ),
              ),
              SizedBox(width: AppSpacing.gutterSm.w),
              Text(
                '$formattedValue · $directionText',
                style: AppTextStyle.labelMd.copyWith(
                  color: valueColor,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ],
          ),
          SizedBox(height: AppSpacing.gutterSm.h),
          ClipRRect(
            borderRadius: BorderRadius.circular(AppRadius.full.r),
            child: Container(
              height: 6.h,
              width: double.infinity,
              color: AppColors.outlineVariant,
              alignment: Alignment.centerLeft,
              child: FractionallySizedBox(
                widthFactor: ratio,
                child: Container(
                  height: 6.h,
                  decoration: BoxDecoration(
                    color: barColor,
                    borderRadius: BorderRadius.circular(AppRadius.full.r),
                  ),
                ),
              ),
            ),
          ),
          if (factor.explanation.isNotEmpty) ...[
            SizedBox(height: AppSpacing.gutterSm.h),
            Text(
              factor.explanation,
              style: AppTextStyle.bodyMd,
            ),
          ],
        ],
      ),
    );
  }
}
