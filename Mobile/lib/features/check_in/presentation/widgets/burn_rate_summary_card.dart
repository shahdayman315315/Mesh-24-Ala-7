import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_button.dart';

/// Dark navy summary card showing the latest burn rate score, ring, and level.
class BurnRateSummaryCard extends StatelessWidget {
  const BurnRateSummaryCard({
    super.key,
    required this.burnRate,
    required this.levelLabel,
    required this.subtitle,
  });

  final double burnRate;
  final String levelLabel;
  final String subtitle;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: EdgeInsets.all(AppSpacing.gutterLg.w),
      decoration: BoxDecoration(
        color: AppColors.primary,
        borderRadius: BorderRadius.circular(AppRadius.xl.r),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            'Your burn rate estimate',
            style: AppTextStyle.labelMd.copyWith(color: AppColors.navyMuted),
          ),
          SizedBox(height: AppSpacing.gutterMd.h),
          Row(
            children: [
              SizedBox(
                width: 96.w,
                height: 96.w,
                child: CustomPaint(
                  painter: _BurnRateRingPainter(progress: burnRate),
                  child: Center(
                    child: Text(
                      burnRate.toStringAsFixed(2),
                      style: AppTextStyle.headlineLg.copyWith(
                        color: AppColors.surfaceWhite,
                      ),
                    ),
                  ),
                ),
              ),
              SizedBox(width: AppSpacing.gutterLg.w),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Container(
                      padding: EdgeInsets.symmetric(
                        horizontal: AppSpacing.gutterMd.w,
                        vertical: AppSpacing.gutterXs.h,
                      ),
                      decoration: BoxDecoration(
                        color: AppColors.accent,
                        borderRadius: BorderRadius.circular(AppRadius.full.r),
                      ),
                      child: Text(
                        levelLabel,
                        style: AppTextStyle.labelSm.copyWith(
                          color: AppColors.onAccent,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                    SizedBox(height: AppSpacing.gutterSm.h),
                    Text(
                      subtitle,
                      style: AppTextStyle.bodyMd.copyWith(
                        color: AppColors.navyMuted,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Dark navy welcome card shown when the user has no previous prediction yet.
class FirstCheckInPromptCard extends StatelessWidget {
  const FirstCheckInPromptCard({super.key, required this.onStartCheckIn});

  final VoidCallback onStartCheckIn;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: EdgeInsets.all(AppSpacing.gutterLg.w),
      decoration: BoxDecoration(
        color: AppColors.primary,
        borderRadius: BorderRadius.circular(AppRadius.xl.r),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            padding: EdgeInsets.symmetric(
              horizontal: AppSpacing.gutterMd.w,
              vertical: AppSpacing.gutterXs.h,
            ),
            decoration: BoxDecoration(
              color: AppColors.accent,
              borderRadius: BorderRadius.circular(AppRadius.full.r),
            ),
            child: Text(
              'First check-in',
              style: AppTextStyle.labelSm.copyWith(
                color: AppColors.onAccent,
                fontWeight: FontWeight.w600,
              ),
            ),
          ),
          SizedBox(height: AppSpacing.gutterMd.h),
          Text(
            'No burn rate estimate yet',
            style: AppTextStyle.headlineMd.copyWith(
              color: AppColors.surfaceWhite,
            ),
          ),
          SizedBox(height: AppSpacing.gutterSm.h),
          Text(
            'Complete your first weekly check-in to see your personal estimate and what contributed to it.',
            style: AppTextStyle.bodyMd.copyWith(color: AppColors.navyMuted),
          ),
          SizedBox(height: AppSpacing.gutterLg.h),
          AppButton(
            label: 'Start your first check-in',
            variant: AppButtonVariant.accent,
            onPressed: onStartCheckIn,
          ),
        ],
      ),
    );
  }
}

class _BurnRateRingPainter extends CustomPainter {
  const _BurnRateRingPainter({required this.progress});

  final double progress;

  @override
  void paint(Canvas canvas, Size size) {
    final strokeWidth = 8.w;
    final center = Offset(size.width / 2, size.height / 2);
    final radius = (size.width - strokeWidth) / 2;

    final trackPaint = Paint()
      ..color = AppColors.navyOutline
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth
      ..strokeCap = StrokeCap.round;

    final activePaint = Paint()
      ..color = AppColors.accent
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth
      ..strokeCap = StrokeCap.round;

    canvas.drawCircle(center, radius, trackPaint);

    final sweepAngle = 2 * math.pi * progress.clamp(0.0, 1.0);
    canvas.drawArc(
      Rect.fromCircle(center: center, radius: radius),
      -math.pi / 2,
      sweepAngle,
      false,
      activePaint,
    );
  }

  @override
  bool shouldRepaint(covariant _BurnRateRingPainter oldDelegate) {
    return oldDelegate.progress != progress;
  }
}
