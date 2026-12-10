import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/reset_password_form_section.dart';

/// New-password screen composing the password reset form section.
class ResetPasswordView extends StatelessWidget {
  const ResetPasswordView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: ResetPasswordFormSection(),
    );
  }
}
