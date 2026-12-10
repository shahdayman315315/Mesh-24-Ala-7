import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/splash_content_section.dart';
import '../widgets/splash_decorations.dart';

/// Splash screen displaying the brand mark while resolving initial navigation.
class SplashView extends StatelessWidget {
  const SplashView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.primary,
      body: Stack(
        children: [
          SplashDecorations(),
          SplashContentSection(),
        ],
      ),
    );
  }
}
