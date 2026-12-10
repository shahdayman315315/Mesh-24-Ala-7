import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/error/error_copy.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../check_in/domain/entities/check_in_entity.dart';
import '../../../check_in/presentation/cubit/check_in_cubit.dart';
import '../../../check_in/presentation/cubit/check_in_state.dart';
import '../../../profile/presentation/cubit/profile_cubit.dart';
import '../../../profile/presentation/cubit/profile_state.dart';
import '../cubit/prediction_cubit.dart';
import '../cubit/prediction_state.dart';
import '../../domain/entities/prediction_entity.dart';
import '../widgets/calculating_progress_ring.dart';
import '../widgets/calculating_step_item.dart';

/// Displays the animated calculation progress and step checklist while
/// fetching the user's burn rate prediction.
class CalculatingStatusSection extends StatefulWidget {
  const CalculatingStatusSection({
    super.key,
    this.checkIn,
  });

  final CheckInEntity? checkIn;

  @override
  State<CalculatingStatusSection> createState() =>
      _CalculatingStatusSectionState();
}

class _CalculatingStatusSectionState extends State<CalculatingStatusSection>
    with SingleTickerProviderStateMixin, WidgetsBindingObserver {
  static const List<String> _stepLabels = [
    'Check-in received',
    'Work profile applied',
    'Preparing your explanation',
  ];
  static const Duration _slowThreshold = Duration(seconds: 15);

  late final AnimationController _controller;
  late final Animation<double> _progressAnimation;
  Timer? _slowTimer;

  bool _sawLoading = false;
  bool _predictionSucceeded = false;
  bool _animationCompleted = false;
  bool _hasNavigated = false;
  bool _isTakingLonger = false;
  PredictionEntity? _latestPrediction;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);

    _controller = AnimationController(
      vsync: this,
      duration: AppConfig.calculatingStepDuration * _stepLabels.length,
    );
    _progressAnimation = CurvedAnimation(
      parent: _controller,
      curve: Curves.easeInOut,
    );

    _controller.addStatusListener((status) {
      if (status == AnimationStatus.completed) {
        _animationCompleted = true;
        _tryNavigateToResult();
      }
    });

    _slowTimer = Timer(_slowThreshold, () {
      if (mounted && !_hasNavigated) {
        setState(() => _isTakingLonger = true);
      }
    });

    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      _startCalculation();
    });
  }

  @override
  void dispose() {
    _slowTimer?.cancel();
    WidgetsBinding.instance.removeObserver(this);
    _controller.dispose();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state != AppLifecycleState.resumed || !mounted || _hasNavigated) return;

    if (_controller.isCompleted) {
      _animationCompleted = true;
    }

    final predictionState = context.read<PredictionCubit>().state;
    if (_sawLoading && predictionState is PredictionSuccess) {
      _latestPrediction = predictionState.prediction;
      _predictionSucceeded = true;
      context.read<CheckInCubit>().loadAvailability();
      _tryNavigateToResult();
    } else if (_sawLoading && predictionState is PredictionError) {
      _navigateToError(predictionState);
    }
  }

  void _startCalculation() {
    final predictionCubit = context.read<PredictionCubit>();
    if (predictionCubit.isSubmittingCheckIn ||
        predictionCubit.state is PredictionLoading) {
      _sawLoading = true;
      _controller.forward();
      return;
    }

    final resolvedCheckIn = _resolveCheckIn();
    if (resolvedCheckIn == null) {
      _hasNavigated = true;
      context.goNamed(AppRoutes.weeklyCheckInName);
      return;
    }

    final profileState = context.read<ProfileCubit>().state;
    final profile = profileState is ProfileSuccess ? profileState.profile : null;

    _controller.forward();
    predictionCubit.calculatePrediction(
      mentalFatigue: resolvedCheckIn.mentalFatigue,
      resourceAllocation: resolvedCheckIn.resourceAllocation,
      profile: profile,
    );
  }

  CheckInEntity? _resolveCheckIn() {
    if (widget.checkIn != null) return widget.checkIn;
    final checkInState = context.read<CheckInCubit>().state;
    if (checkInState is CheckInSuccess) {
      return checkInState.submittedCheckIn;
    }
    return null;
  }

  void _handlePredictionState(BuildContext context, PredictionState state) {
    if (state is PredictionLoading) {
      _sawLoading = true;
      return;
    }

    if (!_sawLoading) return;

    if (state is PredictionSuccess) {
      _latestPrediction = state.prediction;
      _predictionSucceeded = true;
      context.read<CheckInCubit>().loadAvailability();
      _tryNavigateToResult();
    } else if (state is PredictionError) {
      _navigateToError(state);
    }
  }

  void _tryNavigateToResult() {
    if (_predictionSucceeded && _animationCompleted && !_hasNavigated && mounted) {
      _hasNavigated = true;
      _slowTimer?.cancel();
      context.pushReplacementNamed(
        AppRoutes.resultName,
        extra: _latestPrediction,
      );
    }
  }

  void _navigateToError(PredictionError errorState) {
    if (_hasNavigated || !mounted) return;
    _hasNavigated = true;
    _slowTimer?.cancel();
    context.pushReplacementNamed(
      AppRoutes.errorName,
      extra: ErrorRouteArgs(
        errorType: errorState.errorType,
        source: AppErrorSource.prediction,
        mayHaveBeenReceived: errorState.mayHaveBeenReceived,
        submitStartedAtUtc: errorState.submitStartedAtUtc,
      ),
    );
  }

  CalculatingStepStatus _statusForStep(int index) {
    if (_controller.isCompleted) {
      return CalculatingStepStatus.done;
    }
    final activeIndex = (_controller.value * _stepLabels.length)
        .floor()
        .clamp(0, _stepLabels.length - 1);
    if (index < activeIndex) return CalculatingStepStatus.done;
    if (index == activeIndex) return CalculatingStepStatus.inProgress;
    return CalculatingStepStatus.pending;
  }

  @override
  Widget build(BuildContext context) {
    return BlocListener<PredictionCubit, PredictionState>(
      listener: _handlePredictionState,
      child: Center(
        child: SingleChildScrollView(
          padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
          child: AnimatedBuilder(
            animation: _controller,
            builder: (context, _) {
              return Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  CalculatingProgressRing(progress: _progressAnimation.value),
                  SizedBox(height: AppSpacing.gutterXl.h),
                  Text(
                    'Working on\nyour estimate',
                    textAlign: TextAlign.center,
                    style: AppTextStyle.headlineLg,
                  ),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  Text(
                    'This only takes a few seconds.',
                    textAlign: TextAlign.center,
                    style: AppTextStyle.bodyMd,
                  ),
                  SizedBox(height: AppSpacing.gutterXl.h),
                  IntrinsicWidth(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        for (int i = 0; i < _stepLabels.length; i++) ...[
                          CalculatingStepItem(
                            label: _stepLabels[i],
                            status: _statusForStep(i),
                          ),
                          if (i < _stepLabels.length - 1)
                            SizedBox(height: AppSpacing.gutterMd.h),
                        ],
                      ],
                    ),
                  ),
                  if (_isTakingLonger) ...[
                    SizedBox(height: AppSpacing.gutterLg.h),
                    Text(
                      'This is taking longer than usual, please keep the app open.',
                      textAlign: TextAlign.center,
                      style: AppTextStyle.bodyMd,
                    ),
                  ],
                ],
              );
            },
          ),
        ),
      ),
    );
  }
}
