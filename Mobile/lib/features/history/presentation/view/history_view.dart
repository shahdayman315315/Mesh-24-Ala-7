import 'package:flutter/material.dart';

import '../../../../core/theme/app_colors.dart';
import '../sections/history_content_section.dart';

/// History screen displaying the user's weekly burn rate trend and past
/// estimates, or an empty state for new accounts.
class HistoryView extends StatelessWidget {
  const HistoryView({super.key});

  @override
  Widget build(BuildContext context) {
    return const Scaffold(
      backgroundColor: AppColors.surface,
      body: SafeArea(child: HistoryContentSection()),
    );
  }
}
