import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/onboarding_content_section.dart';

/// Onboarding screen introducing the weekly check-in flow.
class OnboardingView extends StatelessWidget {
  const OnboardingView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: OnboardingContentSection(),
    );
  }
}
