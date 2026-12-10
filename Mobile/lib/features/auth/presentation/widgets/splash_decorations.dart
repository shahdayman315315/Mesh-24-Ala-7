import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';

/// Decorative background circles for the Splash screen.
class SplashDecorations extends StatelessWidget {
  const SplashDecorations({super.key});

  @override
  Widget build(BuildContext context) {
    return Stack(
      children: [
        Positioned(
          top: 56.h,
          right: -76.w,
          child: Container(
            width: 210.w,
            height: 210.w,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              border: Border.all(
                color: AppColors.navyOutline.withValues(alpha: 0.65),
                width: 1.2,
              ),
            ),
          ),
        ),
        Positioned(
          bottom: -95.h,
          left: -75.w,
          child: Container(
            width: 270.w,
            height: 270.w,
            decoration: const BoxDecoration(
              shape: BoxShape.circle,
              color: AppColors.navySoft,
            ),
          ),
        ),
      ],
    );
  }
}
