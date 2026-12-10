import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/di/injection_container.dart';
import '../../../../core/error/error_copy.dart';
import '../../../../core/router/routes.dart';
import '../../../check_in/domain/usecases/get_dashboard_usecase.dart';
import '../../../check_in/presentation/cubit/check_in_cubit.dart';
import '../../../history/presentation/cubit/history_cubit.dart';
import '../../../profile/presentation/cubit/profile_cubit.dart';
import '../../domain/entities/prediction_entity.dart';
import '../widgets/error_state_widget.dart';

/// Connects [ErrorCopy] and navigation/retry actions to [ErrorStateWidget].
class ErrorContentSection extends StatefulWidget {
  const ErrorContentSection({
    super.key,
    required this.errorType,
    required this.source,
    this.mayHaveBeenReceived = false,
    this.submitStartedAtUtc,
  });

  final AppErrorType errorType;
  final AppErrorSource source;
  final bool mayHaveBeenReceived;
  final DateTime? submitStartedAtUtc;

  @override
  State<ErrorContentSection> createState() => _ErrorContentSectionState();
}

class _ErrorContentSectionState extends State<ErrorContentSection> {
  bool _isCheckingDashboard = false;

  bool get _shouldCheckDashboardFirst =>
      widget.source == AppErrorSource.prediction &&
      widget.mayHaveBeenReceived;

  Future<void> _handleTryAgain() async {
    switch (widget.source) {
      case AppErrorSource.prediction:
        if (_shouldCheckDashboardFirst) {
          await _checkDashboardBeforeResubmit();
        } else {
          context.goNamed(AppRoutes.weeklyCheckInName);
        }
      case AppErrorSource.history:
        context.read<HistoryCubit>().loadHistory();
        context.goNamed(AppRoutes.historyName);
      case AppErrorSource.profile:
        context.read<ProfileCubit>().loadProfile();
        context.goNamed(AppRoutes.profileName);
    }
  }

  Future<void> _checkDashboardBeforeResubmit() async {
    if (_isCheckingDashboard) return;
    setState(() => _isCheckingDashboard = true);

    final result = await sl<GetDashboardUseCase>()();
    if (!mounted) return;

    PredictionEntity? recoveredPrediction;
    result.fold(
      onSuccess: (dashboard) {
        final latest = dashboard.latestPrediction;
        if (latest != null && _isNewerThanSubmit(latest)) {
          recoveredPrediction = latest;
        }
      },
      onFailure: (_) {},
    );

    if (recoveredPrediction != null) {
      context.read<CheckInCubit>().loadAvailability();
      context.goNamed(
        AppRoutes.resultName,
        extra: recoveredPrediction,
      );
      return;
    }

    setState(() => _isCheckingDashboard = false);
    context.goNamed(AppRoutes.weeklyCheckInName);
  }

  bool _isNewerThanSubmit(PredictionEntity latest) {
    final submitTime = widget.submitStartedAtUtc;
    if (submitTime == null) return false;
    final predictionTime = (latest.submittedAt ?? latest.createdAt).toUtc();
    return !predictionTime.isBefore(
      submitTime.subtract(const Duration(seconds: 30)),
    );
  }

  @override
  Widget build(BuildContext context) {
    final title = _shouldCheckDashboardFirst
        ? ErrorCopy.checkInMayHaveBeenReceivedTitle
        : ErrorCopy.titleFor(type: widget.errorType, source: widget.source);
    final message = _shouldCheckDashboardFirst
        ? ErrorCopy.checkInMayHaveBeenReceivedMessage
        : ErrorCopy.messageFor(type: widget.errorType, source: widget.source);

    return ErrorStateWidget(
      icon: ErrorCopy.iconForType(widget.errorType),
      title: title,
      message: message,
      tryAgainLabel: ErrorCopy.tryAgainLabel,
      isTryingAgain: _isCheckingDashboard,
      onTryAgain: _handleTryAgain,
      backToHomeLabel: ErrorCopy.backToHomeLabel,
      onBackToHome: () => context.goNamed(AppRoutes.homeName),
    );
  }
}
