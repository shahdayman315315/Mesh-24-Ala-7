import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/utils/date_formatter.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_card.dart';
import '../../../../core/widgets/app_empty_state_widget.dart';
import '../../../../core/widgets/app_number_chips.dart';
import '../../../../core/widgets/app_shimmer.dart';
import '../../../../core/widgets/app_slider.dart';
import '../../../prediction/presentation/cubit/prediction_cubit.dart';
import '../../../prediction/presentation/cubit/prediction_state.dart';
import '../../../profile/presentation/cubit/profile_cubit.dart';
import '../../../profile/presentation/cubit/profile_state.dart';
import '../cubit/check_in_cubit.dart';
import '../cubit/check_in_state.dart';
import '../../domain/entities/check_in_entity.dart';
import '../widgets/check_in_info_note.dart';
import '../widgets/check_in_status_state.dart';

/// Weekly check-in section handling availability states (open, locked,
/// already submitted) and submitting the user's weekly inputs.
class WeeklyCheckInSection extends StatefulWidget {
  const WeeklyCheckInSection({super.key});

  @override
  State<WeeklyCheckInSection> createState() => _WeeklyCheckInSectionState();
}

class _WeeklyCheckInSectionState extends State<WeeklyCheckInSection> {
  int? _mentalFatigue;
  int? _resourceAllocation;

  @override
  void initState() {
    super.initState();
    final checkInCubit = context.read<CheckInCubit>();
    if (checkInCubit.state is CheckInInitial) {
      checkInCubit.loadAvailability();
    }
    final profileCubit = context.read<ProfileCubit>();
    if (profileCubit.state is ProfileInitial) {
      profileCubit.loadProfile();
    }
  }

  void _submit() {
    final fatigue = _mentalFatigue;
    final allocation = _resourceAllocation;
    final isPredictionInFlight =
        context.read<PredictionCubit>().isSubmittingCheckIn ||
        context.read<PredictionCubit>().state is PredictionLoading;
    if (fatigue == null ||
        allocation == null ||
        isPredictionInFlight) {
      return;
    }

    context.pushNamed(
      AppRoutes.calculatingName,
      extra: CheckInEntity(
        id: '',
        mentalFatigue: fatigue,
        resourceAllocation: allocation,
        submittedAt: DateTime.now(),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final profileState = context.watch<ProfileCubit>().state;
    final workHours = profileState is ProfileSuccess
        ? profileState.profile.workHoursPerDay
        : AppConfig.defaultWorkHours;

    return BlocBuilder<CheckInCubit, CheckInState>(
      builder: (context, state) {
        final isInitialLoading =
            state is CheckInLoading || state is CheckInInitial;

        if (isInitialLoading) {
          return SingleChildScrollView(
            padding: EdgeInsets.all(AppSpacing.pageMargin.w),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                const AppShimmerCard(height: 76),
                SizedBox(height: AppSpacing.gutterMd.h),
                const AppShimmerCard(height: 190),
                SizedBox(height: AppSpacing.gutterMd.h),
                const AppShimmerCard(height: 170),
                SizedBox(height: AppSpacing.gutterLg.h),
                const AppShimmerCard(height: 54),
              ],
            ),
          );
        }

        if (state is CheckInError) {
          return AppEmptyStateWidget(
            icon: Icons.cloud_off_rounded,
            title: 'Unable to load check-in',
            description: state.message,
            primaryButtonLabel: 'Try again',
            onPrimaryPressed: () =>
                context.read<CheckInCubit>().loadAvailability(),
          );
        }

        if (state is CheckInSuccess && !state.availability.isOpen) {
          final nextOpen = state.availability.nextOpenDate;
          final nextOpenLabel = nextOpen != null
              ? DateFormatter.monthDay(nextOpen)
              : '';
          return CheckInStatusState(
            availability: state.availability,
            nextOpenLabel: nextOpenLabel,
            onViewResult: () => context.pushNamed(
              AppRoutes.resultName,
              extra: state.dashboard?.latestPrediction,
            ),
            onBackHome: () => context.goNamed(AppRoutes.homeName),
          );
        }

        final isPredictionInFlight = context.select<PredictionCubit, bool>(
          (cubit) =>
              cubit.isSubmittingCheckIn || cubit.state is PredictionLoading,
        );
        final isSubmitting = isPredictionInFlight;
        final canSubmit =
            _mentalFatigue != null &&
            _resourceAllocation != null &&
            !isSubmitting;

        return SafeArea(
          child: SingleChildScrollView(
            padding: EdgeInsets.all(AppSpacing.pageMargin.w),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Text(
                  'How has your week felt?',
                  style: AppTextStyle.headlineMd,
                ),
                SizedBox(height: AppSpacing.gutterXs.h),
                Text(
                  'Set both values below to calculate your weekly burn rate estimate.',
                  style: AppTextStyle.bodyMd,
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
                CheckInInfoNote(workHoursPerDay: workHours),
                SizedBox(height: AppSpacing.gutterMd.h),
                AppCard(
                  padding: EdgeInsets.all(AppSpacing.gutterLg.w),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Mental fatigue', style: AppTextStyle.titleMd),
                      SizedBox(height: AppSpacing.gutterXs.h),
                      Text(
                        _mentalFatigue == null
                            ? 'Move the slider to rate how drained you feel.'
                            : 'Your current fatigue rating for this week.',
                        style: AppTextStyle.bodyMd,
                      ),
                      SizedBox(height: AppSpacing.gutterMd.h),
                      AppSlider(
                        value:
                            _mentalFatigue ?? AppConfig.defaultMentalFatigue,
                        min: AppConfig.mentalFatigueMin,
                        max: AppConfig.mentalFatigueMax,
                        onChanged: (value) =>
                            setState(() => _mentalFatigue = value),
                      ),
                    ],
                  ),
                ),
                SizedBox(height: AppSpacing.gutterMd.h),
                AppCard(
                  padding: EdgeInsets.all(AppSpacing.gutterLg.w),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Resource allocation',
                        style: AppTextStyle.titleMd,
                      ),
                      SizedBox(height: AppSpacing.gutterXs.h),
                      Text(
                        'Number of projects or tasks on your plate this week.',
                        style: AppTextStyle.bodyMd,
                      ),
                      SizedBox(height: AppSpacing.gutterMd.h),
                      AppNumberChips(
                        selectedValue: _resourceAllocation,
                        min: AppConfig.resourceAllocationMin,
                        max: AppConfig.resourceAllocationMax,
                        chipsPerRow: AppConfig.resourceAllocationChipsPerRow,
                        lowLabel: 'Light load',
                        highLabel: 'Heavy load',
                        onSelected: (value) =>
                            setState(() => _resourceAllocation = value),
                      ),
                    ],
                  ),
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
                AppButton(
                  label: 'See my estimate',
                  isLoading: isSubmitting,
                  onPressed: canSubmit ? _submit : null,
                ),
                SizedBox(height: AppSpacing.gutterMd.h),
              ],
            ),
          ),
        );
      },
    );
  }
}
