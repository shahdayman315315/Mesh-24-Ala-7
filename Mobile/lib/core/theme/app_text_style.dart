import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:google_fonts/google_fonts.dart';

import 'app_colors.dart';

/// Typography tokens from steady_design_system.md.
/// Uses Lora for headings/key numbers and DM Sans for body/labels/buttons.
class AppTextStyle {
  AppTextStyle._();

  static TextStyle get displayLg => GoogleFonts.lora(
    fontSize: 36.sp,
    fontWeight: FontWeight.w500,
    height: 42 / 36,
    letterSpacing: -0.4,
    color: AppColors.onSurface,
  );

  static TextStyle get displayLgMobile => GoogleFonts.lora(
    fontSize: 32.sp,
    fontWeight: FontWeight.w500,
    height: 38 / 32,
    letterSpacing: -0.3,
    color: AppColors.onSurface,
  );

  static TextStyle get headlineLg => GoogleFonts.lora(
    fontSize: 28.sp,
    fontWeight: FontWeight.w500,
    height: 34 / 28,
    letterSpacing: -0.2,
    color: AppColors.onSurface,
  );

  static TextStyle get headlineMd => GoogleFonts.lora(
    fontSize: 22.sp,
    fontWeight: FontWeight.w500,
    height: 28 / 22,
    letterSpacing: 0,
    color: AppColors.onSurface,
  );

  static TextStyle get titleMd => GoogleFonts.lora(
    fontSize: 20.sp,
    fontWeight: FontWeight.w500,
    height: 26 / 20,
    letterSpacing: 0,
    color: AppColors.onSurface,
  );

  static TextStyle get bodyLg => GoogleFonts.dmSans(
    fontSize: 16.sp,
    fontWeight: FontWeight.w400,
    height: 24 / 16,
    letterSpacing: 0,
    color: AppColors.onSurface,
  );

  static TextStyle get bodyMd => GoogleFonts.dmSans(
    fontSize: 15.sp,
    fontWeight: FontWeight.w400,
    height: 22 / 15,
    letterSpacing: 0,
    color: AppColors.onSurfaceVariant,
  );

  static TextStyle get labelLg => GoogleFonts.dmSans(
    fontSize: 16.sp,
    fontWeight: FontWeight.w600,
    height: 22 / 16,
    letterSpacing: 0,
    color: AppColors.onSurface,
  );

  static TextStyle get labelMd => GoogleFonts.dmSans(
    fontSize: 14.sp,
    fontWeight: FontWeight.w500,
    height: 20 / 14,
    letterSpacing: 0,
    color: AppColors.onSurface,
  );

  static TextStyle get labelSm => GoogleFonts.dmSans(
    fontSize: 12.sp,
    fontWeight: FontWeight.w500,
    height: 16 / 12,
    letterSpacing: 0,
    color: AppColors.onSurfaceVariant,
  );
}
