import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';

import '../theme/app_colors.dart';
import '../theme/app_spacing.dart';

/// Flat ivory card with 1px hairline border and 20px rounded corners.
class AppCard extends StatelessWidget {
  const AppCard({
    super.key,
    required this.child,
    this.padding,
    this.color,
    this.borderColor,
    this.borderRadius,
    this.onTap,
  });

  final Widget child;
  final EdgeInsetsGeometry? padding;
  final Color? color;
  final Color? borderColor;
  final double? borderRadius;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final radius = BorderRadius.circular((borderRadius ?? AppRadius.xl).r);

    final content = Container(
      padding: padding ?? EdgeInsets.all(AppSpacing.gutterMd.w),
      decoration: BoxDecoration(
        color: color ?? AppColors.surfaceCard,
        borderRadius: radius,
        border: Border.all(
          color: borderColor ?? AppColors.outlineVariant,
          width: 1,
        ),
      ),
      child: child,
    );

    if (onTap == null) return content;

    return Material(
      color: Colors.transparent,
      borderRadius: radius,
      child: InkWell(onTap: onTap, borderRadius: radius, child: content),
    );
  }
}
