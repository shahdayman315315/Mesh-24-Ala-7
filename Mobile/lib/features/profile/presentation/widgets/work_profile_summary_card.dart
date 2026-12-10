import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_card.dart';
import '../../domain/entities/work_profile_entity.dart';

/// Read-only summary card showing the user's current work profile values.
class WorkProfileSummaryCard extends StatelessWidget {
  const WorkProfileSummaryCard({
    super.key,
    required this.profile,
  });

  final WorkProfileEntity profile;

  String _formatHours(double hours) {
    if (hours == hours.roundToDouble()) {
      return hours.toInt().toString();
    }
    return hours
        .toStringAsFixed(AppConfig.workHoursMaxDecimals)
        .replaceFirst(RegExp(r'0+$'), '')
        .replaceFirst(RegExp(r'\.$'), '');
  }

  @override
  Widget build(BuildContext context) {
    final rows = [
      (label: 'Gender', value: profile.gender.label),
      (label: 'Company type', value: profile.companyType.label),
      (label: 'Job level', value: '${profile.jobLevel}'),
      (
        label: 'Work hours per day',
        value: '${_formatHours(profile.workHoursPerDay)} hours',
      ),
      (
        label: 'Work-from-home setup',
        value: profile.hasWfhSetup ? 'Yes' : 'No',
      ),
    ];

    return AppCard(
      padding: EdgeInsets.symmetric(
        horizontal: AppSpacing.gutterMd.w,
        vertical: AppSpacing.gutterXs.h,
      ),
      child: Column(
        children: [
          for (int i = 0; i < rows.length; i++) ...[
            _ProfileSummaryRow(
              label: rows[i].label,
              value: rows[i].value,
            ),
            if (i < rows.length - 1)
              const Divider(
                height: 1,
                thickness: 1,
                color: AppColors.outlineVariant,
              ),
          ],
        ],
      ),
    );
  }
}

class _ProfileSummaryRow extends StatelessWidget {
  const _ProfileSummaryRow({
    required this.label,
    required this.value,
  });

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: EdgeInsets.symmetric(vertical: AppSpacing.gutterMd.h),
      child: Row(
        children: [
          Expanded(
            child: Text(label, style: AppTextStyle.bodyMd),
          ),
          SizedBox(width: AppSpacing.gutterSm.w),
          Text(
            value,
            style: AppTextStyle.labelMd.copyWith(color: AppColors.onSurface),
          ),
        ],
      ),
    );
  }
}
