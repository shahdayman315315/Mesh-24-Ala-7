import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/di/injection_container.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../domain/constants/prediction_copy.dart';
import '../../domain/entities/prediction_entity.dart';
import '../cubit/prediction_cubit.dart';
import '../sections/result_content_section.dart';

/// Screen displaying the user's burn rate estimate, SHAP factor contributions,
/// submitted check-in summary, disclaimer, and navigation actions.
class ResultView extends StatelessWidget {
  const ResultView({
    super.key,
    this.prediction,
    this.returnToPrevious = false,
  });

  final PredictionEntity? prediction;
  final bool returnToPrevious;

  void _handleBack(BuildContext context) {
    if (returnToPrevious && context.canPop()) {
      context.pop();
      return;
    }
    context.goNamed(AppRoutes.homeName);
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: returnToPrevious,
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
            PredictionCopy.screenTitle,
            style: AppTextStyle.labelLg,
          ),
        ),
        body: SafeArea(
          child: BlocProvider<PredictionCubit>(
            create: (_) => sl<PredictionCubit>(),
            child: ResultContentSection(prediction: prediction),
          ),
        ),
      ),
    );
  }
}
