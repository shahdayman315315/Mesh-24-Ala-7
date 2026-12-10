import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';

/// Header for the History screen with editorial title and subtitle.
class HistoryHeader extends StatelessWidget {
  const HistoryHeader({super.key});

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text('Your history', style: AppTextStyle.headlineLg),
        SizedBox(height: AppSpacing.gutterXs.h),
        Text('Your weekly estimates', style: AppTextStyle.bodyMd),
      ],
    );
  }
}
