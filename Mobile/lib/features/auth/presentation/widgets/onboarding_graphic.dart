import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_text_style.dart';

enum OnboardingGraphicType { gauge, factors, privacy }

/// Soft-gold circular illustration used across onboarding pages.
class OnboardingGraphic extends StatelessWidget {
  const OnboardingGraphic({
    super.key,
    required this.type,
  });

  final OnboardingGraphicType type;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 236.w,
      height: 236.w,
      decoration: const BoxDecoration(
        color: AppColors.accentSoft,
        shape: BoxShape.circle,
      ),
      child: Center(
        child: switch (type) {
          OnboardingGraphicType.gauge => const _GaugeRing(value: 0.68),
          OnboardingGraphicType.factors => const _IconCircleBadge(
            icon: Icons.bar_chart_rounded,
          ),
          OnboardingGraphicType.privacy => const _IconCircleBadge(
            icon: Icons.lock_outline_rounded,
          ),
        },
      ),
    );
  }
}

class _GaugeRing extends StatelessWidget {
  const _GaugeRing({required this.value});

  final double value;

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      width: 148.w,
      height: 148.w,
      child: CustomPaint(
        painter: _GaugeRingPainter(progress: value),
        child: Center(
          child: Text(
            value.toStringAsFixed(2),
            style: AppTextStyle.displayLg.copyWith(color: AppColors.primary),
          ),
        ),
      ),
    );
  }
}

class _GaugeRingPainter extends CustomPainter {
  const _GaugeRingPainter({required this.progress});

  final double progress;

  @override
  void paint(Canvas canvas, Size size) {
    final strokeWidth = 12.w;
    final center = Offset(size.width / 2, size.height / 2);
    final radius = (size.width - strokeWidth) / 2;
    final rect = Rect.fromCircle(center: center, radius: radius);

    final trackPaint = Paint()
      ..color = AppColors.surfaceWhite
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth;

    final progressPaint = Paint()
      ..color = AppColors.primary
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth
      ..strokeCap = StrokeCap.round;

    canvas.drawCircle(center, radius, trackPaint);
    canvas.drawArc(
      rect,
      -math.pi / 2,
      2 * math.pi * progress,
      false,
      progressPaint,
    );
  }

  @override
  bool shouldRepaint(covariant _GaugeRingPainter oldDelegate) =>
      oldDelegate.progress != progress;
}

class _IconCircleBadge extends StatelessWidget {
  const _IconCircleBadge({required this.icon});

  final IconData icon;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 120.w,
      height: 120.w,
      decoration: BoxDecoration(
        color: AppColors.surfaceCard,
        shape: BoxShape.circle,
        border: Border.all(color: AppColors.outlineVariant, width: 1.5),
      ),
      child: Icon(
        icon,
        size: 48.sp,
        color: AppColors.primary,
      ),
    );
  }
}
