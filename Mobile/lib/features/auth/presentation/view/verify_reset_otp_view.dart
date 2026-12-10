import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/verify_reset_otp_section.dart';

/// OTP verification screen for the forgot-password Email OTP flow.
class VerifyResetOtpView extends StatelessWidget {
  const VerifyResetOtpView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: VerifyResetOtpSection(),
    );
  }
}
