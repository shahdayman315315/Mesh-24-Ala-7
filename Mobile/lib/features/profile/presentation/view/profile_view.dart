import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/profile_content_section.dart';

/// Profile screen displaying the user's account header, editable work profile,
/// privacy notice, and sign-out action.
class ProfileView extends StatelessWidget {
  const ProfileView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: SafeArea(child: ProfileContentSection()),
    );
  }
}
