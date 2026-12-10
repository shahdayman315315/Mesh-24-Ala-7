import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/forgot_password_form_section.dart';

/// Forgot-password screen composing the reset-password form section.
class ForgotPasswordView extends StatelessWidget {
  const ForgotPasswordView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: ForgotPasswordFormSection(),
    );
  }
}
