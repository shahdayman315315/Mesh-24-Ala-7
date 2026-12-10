import 'package:flutter/material.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/widgets/app_empty_state_widget.dart';
import '../widgets/history_header.dart';

/// Standalone empty history screen matching the Steady empty state design.
class HistoryEmptyView extends StatelessWidget {
  const HistoryEmptyView({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      backgroundColor: AppColors.surface,
      body: SafeArea(
        child: Padding(
          padding: EdgeInsets.all(AppSpacing.pageMargin.w),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const HistoryHeader(),
              Expanded(
                child: AppEmptyStateWidget(
                  icon: Icons.trending_up_rounded,
                  title: 'Your first estimate\nis one check-in away',
                  description:
                      'After each weekly check-in, your estimates will appear here.',
                  primaryButtonLabel: 'Start check-in',
                  onPrimaryPressed: () =>
                      context.goNamed(AppRoutes.weeklyCheckInName),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
