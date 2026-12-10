import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_spacing.dart';
import '../../../../core/widgets/app_shimmer.dart';
import 'history_header.dart';

/// Shimmer placeholder shown briefly while history entries load.
class HistoryShimmer extends StatelessWidget {
  const HistoryShimmer({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: EdgeInsets.all(AppSpacing.pageMargin.w),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const HistoryHeader(),
          SizedBox(height: AppSpacing.gutterLg.h),
          const AppShimmerCard(height: 184),
          SizedBox(height: AppSpacing.gutterLg.h),
          const AppShimmerCard(height: 64),
          SizedBox(height: AppSpacing.gutterMd.h),
          const AppShimmerCard(height: 64),
          SizedBox(height: AppSpacing.gutterMd.h),
          const AppShimmerCard(height: 64),
        ],
      ),
    );
  }
}
