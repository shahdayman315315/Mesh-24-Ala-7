import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/error/error_copy.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_text_style.dart';
import '../sections/error_content_section.dart';

/// Full-screen error view shown when a flow (such as prediction calculation)
/// fails, offering safe retry and home navigation.
class ErrorView extends StatelessWidget {
  const ErrorView({
    super.key,
    this.errorType = AppErrorType.generic,
    this.source = AppErrorSource.prediction,
    this.mayHaveBeenReceived = false,
    this.submitStartedAtUtc,
  });

  final AppErrorType errorType;
  final AppErrorSource source;
  final bool mayHaveBeenReceived;
  final DateTime? submitStartedAtUtc;

  void _handleBack(BuildContext context) {
    switch (source) {
      case AppErrorSource.prediction:
        context.goNamed(AppRoutes.weeklyCheckInName);
      case AppErrorSource.history:
        context.goNamed(AppRoutes.historyName);
      case AppErrorSource.profile:
        context.goNamed(AppRoutes.profileName);
    }
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) {
          _handleBack(context);
        }
      },
      child: Scaffold(
        backgroundColor: AppColors.surface,
        appBar: AppBar(
          backgroundColor: AppColors.surface,
          elevation: 0,
          scrolledUnderElevation: 0,
          centerTitle: true,
          leading: IconButton(
            icon: const Icon(
              Icons.chevron_left_rounded,
              color: AppColors.primary,
            ),
            onPressed: () => _handleBack(context),
          ),
          title: Text(
            ErrorCopy.appBarTitleForSource(source),
            style: AppTextStyle.labelLg,
          ),
        ),
        body: SafeArea(
          child: ErrorContentSection(
            errorType: errorType,
            source: source,
            mayHaveBeenReceived: mayHaveBeenReceived,
            submitStartedAtUtc: submitStartedAtUtc,
          ),
        ),
      ),
    );
  }
}
