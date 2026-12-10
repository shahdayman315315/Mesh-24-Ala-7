import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/utils/date_formatter.dart';
import '../../domain/constants/prediction_copy.dart';
import '../../domain/entities/prediction_entity.dart';

/// Displays the circular burn rate score ring, level pill badge, date subtitle,
/// and plain-language level summary.
class ResultScoreHeader extends StatelessWidget {
  const ResultScoreHeader({
    super.key,
    required this.prediction,
  });

  final PredictionEntity prediction;

  @override
  Widget build(BuildContext context) {
    final level = BurnRateLevel.fromScore(prediction.burnRate);
    final dateLabel = DateFormatter.relativeDayLabel(prediction.createdAt);

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            SizedBox(
              width: 96.w,
              height: 96.w,
              child: CustomPaint(
                painter: _ResultScoreRingPainter(progress: prediction.burnRate),
                child: Center(
                  child: Text(
                    prediction.burnRate.toStringAsFixed(2),
                    style: AppTextStyle.headlineLg,
                  ),
                ),
              ),
            ),
            SizedBox(width: AppSpacing.gutterLg.w),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  _LevelBadge(level: level),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  Text(
                    '${PredictionCopy.modelEstimatePrefix} · $dateLabel',
                    style: AppTextStyle.bodyMd,
                  ),
                ],
              ),
            ),
          ],
        ),
        SizedBox(height: AppSpacing.gutterMd.h),
        Text(
          PredictionCopy.messageForLevel(level),
          style: AppTextStyle.bodyLg,
        ),
      ],
    );
  }
}

class _LevelBadge extends StatelessWidget {
  const _LevelBadge({required this.level});

  final BurnRateLevel level;

  @override
  Widget build(BuildContext context) {
    final Color backgroundColor;
    final Color textColor;

    switch (level) {
      case BurnRateLevel.low:
        backgroundColor = AppColors.decrease;
        textColor = AppColors.onDecrease;
      case BurnRateLevel.moderate:
        backgroundColor = AppColors.accent;
        textColor = AppColors.onAccent;
      case BurnRateLevel.high:
        backgroundColor = AppColors.primary;
        textColor = AppColors.surfaceWhite;
    }

    return Container(
      padding: EdgeInsets.symmetric(
        horizontal: AppSpacing.gutterMd.w,
        vertical: AppSpacing.gutterXs.h,
      ),
      decoration: BoxDecoration(
        color: backgroundColor,
        borderRadius: BorderRadius.circular(AppRadius.full.r),
      ),
      child: Text(
        level.label,
        style: AppTextStyle.labelSm.copyWith(
          color: textColor,
          fontWeight: FontWeight.w600,
        ),
      ),
    );
  }
}

class _ResultScoreRingPainter extends CustomPainter {
  const _ResultScoreRingPainter({required this.progress});

  final double progress;

  @override
  void paint(Canvas canvas, Size size) {
    final strokeWidth = 8.w;
    final center = Offset(size.width / 2, size.height / 2);
    final radius = (size.width - strokeWidth) / 2;

    final trackPaint = Paint()
      ..color = AppColors.outlineVariant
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
  bool shouldRepaint(covariant _ResultScoreRingPainter oldDelegate) {
    return oldDelegate.progress != progress;
  }
}
