import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/create_account_form_section.dart';

/// Create-account screen composing the registration form section.
class CreateAccountView extends StatelessWidget {
  const CreateAccountView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: CreateAccountFormSection(),
    );
  }
}
