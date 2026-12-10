import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';

/// Top-right soft gold decorative circle with an inner navy outline.
class AuthHeaderDecoration extends StatelessWidget {
  const AuthHeaderDecoration({super.key});

  @override
  Widget build(BuildContext context) {
    return Positioned(
      top: -54.h,
      right: -52.w,
      child: Container(
        width: 220.w,
        height: 220.w,
        decoration: const BoxDecoration(
          color: AppColors.accentSoft,
          shape: BoxShape.circle,
        ),
        child: Center(
          child: Container(
            width: 144.w,
            height: 144.w,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              border: Border.all(
                color: AppColors.primary,
                width: 1,
              ),
            ),
          ),
        ),
      ),
    );
  }
}
