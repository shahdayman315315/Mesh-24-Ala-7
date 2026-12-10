import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';

/// Rounded-square brand badge displaying the minimal gauge mark.
class BrandLogoBadge extends StatelessWidget {
  const BrandLogoBadge({
    super.key,
    this.size = 76,
    this.borderRadius = AppRadius.xl,
    this.backgroundColor = AppColors.accent,
    this.iconColor = AppColors.primary,
  });

  final double size;
  final double borderRadius;
  final Color backgroundColor;
  final Color iconColor;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: size.w,
      height: size.w,
      decoration: BoxDecoration(
        color: backgroundColor,
        borderRadius: BorderRadius.circular(borderRadius.r),
      ),
      child: Center(
        child: CustomPaint(
          size: Size((size * 0.42).w, (size * 0.42).w),
          painter: _GaugeMarkPainter(color: iconColor),
        ),
      ),
    );
  }
}

class _GaugeMarkPainter extends CustomPainter {
  const _GaugeMarkPainter({required this.color});

  final Color color;

  @override
  void paint(Canvas canvas, Size size) {
    final strokeWidth = size.width * 0.11;
    final paint = Paint()
      ..color = color
      ..style = PaintingStyle.stroke
      ..strokeWidth = strokeWidth
      ..strokeCap = StrokeCap.round;

    final center = Offset(size.width / 2, size.height * 0.64);
    final radius = size.width * 0.44;
    final rect = Rect.fromCircle(center: center, radius: radius);

    // Semi-circular gauge arc from left to right.
    canvas.drawArc(rect, math.pi, math.pi, false, paint);

    // Needle tilted slightly to the right.
    final needleEnd = Offset(
      center.dx + radius * 0.52 * math.cos(-math.pi / 4),
      center.dy + radius * 0.52 * math.sin(-math.pi / 4),
    );
    canvas.drawLine(center, needleEnd, paint);
  }

  @override
  bool shouldRepaint(covariant _GaugeMarkPainter oldDelegate) =>
      oldDelegate.color != color;
}
