import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_spacing.dart';
import '../../../../core/widgets/app_shimmer.dart';

/// Brief shimmer placeholder while the user's profile loads.
class ProfileShimmer extends StatelessWidget {
  const ProfileShimmer({super.key});

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: EdgeInsets.all(AppSpacing.pageMargin.w),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const AppShimmerCard(height: 72),
          SizedBox(height: AppSpacing.gutterLg.h),
          const AppShimmerCard(height: 240),
          SizedBox(height: AppSpacing.gutterLg.h),
          const AppShimmerCard(height: 96),
        ],
      ),
    );
  }
}
