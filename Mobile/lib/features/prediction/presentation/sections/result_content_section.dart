import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/error/error_copy.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_empty_state_widget.dart';
import '../../../../core/widgets/app_shimmer.dart';
import '../../domain/constants/prediction_copy.dart';
import '../../domain/entities/prediction_entity.dart';
import '../cubit/prediction_cubit.dart';
import '../cubit/prediction_state.dart';
import '../widgets/check_in_inputs_summary.dart';
import '../widgets/prediction_disclaimer_card.dart';
import '../widgets/result_score_header.dart';
import '../widgets/shap_factor_row.dart';

/// Displays the burn rate result, SHAP factor breakdown, submitted inputs,
/// disclaimer, and navigation actions.
class ResultContentSection extends StatefulWidget {
  const ResultContentSection({
    super.key,
    this.prediction,
  });

  final PredictionEntity? prediction;

  @override
  State<ResultContentSection> createState() => _ResultContentSectionState();
}

class _ResultContentSectionState extends State<ResultContentSection> {
  bool get _needsFullFetch {
    final direct = widget.prediction;
    if (direct == null) return true;
    return direct.shapFactors.isEmpty && direct.id.isNotEmpty;
  }

  void _fetchResult() {
    final cubit = context.read<PredictionCubit>();
    final checkInId = widget.prediction?.id ?? '';
    if (checkInId.isNotEmpty) {
      cubit.loadCheckInPrediction(checkInId: checkInId);
    } else {
      cubit.loadLatestPrediction();
    }
  }

  @override
  void initState() {
    super.initState();
    if (_needsFullFetch) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        if (!mounted) return;
        final cubit = context.read<PredictionCubit>();
        if (cubit.state is PredictionInitial) {
          _fetchResult();
        }
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final directPrediction = widget.prediction;
    if (directPrediction != null && !_needsFullFetch) {
      return _ResultBody(prediction: directPrediction);
    }

    return BlocBuilder<PredictionCubit, PredictionState>(
      builder: (context, state) {
        if (state is PredictionLoading || state is PredictionInitial) {
          return const _ResultShimmer();
        }

        if (state is PredictionError) {
          return AppEmptyStateWidget(
            icon: ErrorCopy.iconForType(state.errorType),
            iconBackgroundColor: AppColors.increaseSoft,
            iconColor: AppColors.increase,
            title: ErrorCopy.titleFor(
              type: state.errorType,
              source: AppErrorSource.prediction,
            ),
            description: ErrorCopy.messageFor(
              type: state.errorType,
              source: AppErrorSource.prediction,
            ),
            primaryButtonLabel: ErrorCopy.tryAgainLabel,
            onPrimaryPressed: _fetchResult,
            secondaryButtonLabel: ErrorCopy.backToHomeLabel,
            onSecondaryPressed: () => context.goNamed(AppRoutes.homeName),
          );
        }

        if (state is PredictionEmpty) {
          return AppEmptyStateWidget(
            icon: Icons.insights_rounded,
            title: PredictionCopy.emptyTitle,
            description: PredictionCopy.emptyDescription,
            primaryButtonLabel: PredictionCopy.backToHomeLabel,
            onPrimaryPressed: () => context.goNamed(AppRoutes.homeName),
          );
        }

        if (state is PredictionSuccess) {
          return _ResultBody(prediction: state.prediction);
        }

        return AppEmptyStateWidget(
          icon: Icons.insights_rounded,
          title: PredictionCopy.emptyTitle,
          description: PredictionCopy.emptyDescription,
          primaryButtonLabel: PredictionCopy.backToHomeLabel,
          onPrimaryPressed: () => context.goNamed(AppRoutes.homeName),
        );
      },
    );
  }
}

class _ResultBody extends StatelessWidget {
  const _ResultBody({required this.prediction});

  final PredictionEntity prediction;

  @override
  Widget build(BuildContext context) {
    final maxAbs = prediction.shapFactors.isEmpty
        ? 0.0
        : prediction.shapFactors
              .map((factor) => factor.contribution.abs())
              .reduce(math.max);

    return SingleChildScrollView(
      padding: EdgeInsets.all(AppSpacing.pageMargin.w),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ResultScoreHeader(prediction: prediction),
          SizedBox(height: AppSpacing.gutterXl.h),
          Text(
            PredictionCopy.whatContributedTitle,
            style: AppTextStyle.headlineMd,
          ),
          SizedBox(height: AppSpacing.gutterSm.h),
          for (int i = 0; i < prediction.shapFactors.length; i++) ...[
            ShapFactorRow(
              factor: prediction.shapFactors[i],
              maxAbsContribution: maxAbs,
            ),
            if (i < prediction.shapFactors.length - 1)
              const Divider(
                height: 1,
                thickness: 1,
                color: AppColors.outlineVariant,
              ),
          ],
          if (prediction.mentalFatigue != null ||
              prediction.resourceAllocation != null) ...[
            SizedBox(height: AppSpacing.gutterLg.h),
            CheckInInputsSummary(
              mentalFatigue: prediction.mentalFatigue,
              resourceAllocation: prediction.resourceAllocation,
            ),
          ],
          SizedBox(height: AppSpacing.gutterLg.h),
          PredictionDisclaimerCard(modelNote: prediction.modelNote),
          SizedBox(height: AppSpacing.gutterLg.h),
          AppButton(
            label: PredictionCopy.backToHomeLabel,
            onPressed: () => context.goNamed(AppRoutes.homeName),
          ),
          SizedBox(height: AppSpacing.gutterSm.h),
          AppButton(
            label: PredictionCopy.viewHistoryLabel,
            variant: AppButtonVariant.outlined,
            onPressed: () => context.goNamed(AppRoutes.historyName),
          ),
          SizedBox(height: AppSpacing.gutterMd.h),
        ],
      ),
    );
  }
}

class _ResultShimmer extends StatelessWidget {
  const _ResultShimmer();

  @override
  Widget build(BuildContext context) {
    return SingleChildScrollView(
      padding: EdgeInsets.all(AppSpacing.pageMargin.w),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          const AppShimmerCard(height: 120),
          SizedBox(height: AppSpacing.gutterLg.h),
          const AppShimmerCard(height: 220),
          SizedBox(height: AppSpacing.gutterMd.h),
          const AppShimmerCard(height: 96),
          SizedBox(height: AppSpacing.gutterMd.h),
          const AppShimmerCard(height: 76),
        ],
      ),
    );
  }
}
