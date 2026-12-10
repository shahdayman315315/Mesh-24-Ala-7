import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/error/error_copy.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/utils/app_validators.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_number_chips.dart';
import '../../../../core/widgets/app_shimmer.dart';
import '../../../../core/widgets/app_text_field.dart';
import '../../../../core/widgets/app_toast.dart';
import '../../domain/constants/profile_copy.dart';
import '../../domain/entities/work_profile_entity.dart';
import '../cubit/profile_cubit.dart';
import '../cubit/profile_state.dart';
import '../widgets/pill_toggle_selector.dart';
import '../widgets/wfh_setup_card.dart';

/// Work profile form section wired to [ProfileCubit] for loading, validating,
/// and saving the employee's baseline work details.
class WorkProfileFormSection extends StatefulWidget {
  const WorkProfileFormSection({super.key});

  @override
  State<WorkProfileFormSection> createState() => _WorkProfileFormSectionState();
}

class _WorkProfileFormSectionState extends State<WorkProfileFormSection> {
  Gender _gender = Gender.female;
  CompanyType _companyType = CompanyType.service;
  int _jobLevel = AppConfig.defaultJobLevel;
  double _workHoursPerDay = AppConfig.defaultWorkHours;
  bool _hasWfhSetup = true;
  bool _isSaving = false;
  late final TextEditingController _workHoursController;

  String? _genderServerError;
  String? _companyTypeServerError;
  String? _jobLevelServerError;
  String? _workHoursServerError;
  String? _wfhServerError;

  @override
  void initState() {
    super.initState();
    _workHoursController = TextEditingController(
      text: _formatHours(_workHoursPerDay),
    );
    final cubit = context.read<ProfileCubit>();
    final currentState = cubit.state;
    if (currentState is ProfileSuccess) {
      _applyProfile(currentState.profile);
    }
  }

  @override
  void dispose() {
    _workHoursController.dispose();
    super.dispose();
  }

  String _formatHours(double hours) {
    if (hours == hours.roundToDouble()) {
      return hours.toInt().toString();
    }
    return hours
        .toStringAsFixed(AppConfig.workHoursMaxDecimals)
        .replaceFirst(RegExp(r'0+$'), '')
        .replaceFirst(RegExp(r'\.$'), '');
  }

  void _applyProfile(WorkProfileEntity profile) {
    _gender = profile.gender;
    _companyType = profile.companyType;
    _jobLevel = profile.jobLevel.clamp(
      AppConfig.jobLevelMin,
      AppConfig.jobLevelMax,
    );
    _workHoursPerDay = profile.workHoursPerDay.clamp(
      AppConfig.workHoursMin.toDouble(),
      AppConfig.workHoursMax.toDouble(),
    );
    _workHoursController.text = _formatHours(_workHoursPerDay);
    _hasWfhSetup = profile.hasWfhSetup;
  }

  void _clearServerErrors() {
    if (_genderServerError != null ||
        _companyTypeServerError != null ||
        _jobLevelServerError != null ||
        _workHoursServerError != null ||
        _wfhServerError != null) {
      setState(() {
        _genderServerError = null;
        _companyTypeServerError = null;
        _jobLevelServerError = null;
        _workHoursServerError = null;
        _wfhServerError = null;
      });
    }
  }

  void _submit() {
    _clearServerErrors();

    final jobLevelError = AppValidators.jobLevel(_jobLevel);
    if (jobLevelError != null) {
      setState(() => _jobLevelServerError = jobLevelError);
      return;
    }

    final workHoursError = AppValidators.workHoursText(
      _workHoursController.text,
    );
    if (workHoursError != null) {
      setState(() => _workHoursServerError = workHoursError);
      return;
    }

    _workHoursPerDay = double.parse(_workHoursController.text.trim());
    setState(() => _isSaving = true);
    context.read<ProfileCubit>().saveProfile(
      WorkProfileEntity(
        gender: _gender,
        companyType: _companyType,
        jobLevel: _jobLevel,
        workHoursPerDay: _workHoursPerDay,
        hasWfhSetup: _hasWfhSetup,
      ),
    );
  }

  void _handleProfileState(BuildContext context, ProfileState state) {
    if (!(ModalRoute.of(context)?.isCurrent ?? true)) return;

    if (state is ProfileError) {
      final wasSaving = _isSaving;
      _isSaving = false;
      if (!wasSaving) {
        AppToast.showError(
          context,
          ErrorCopy.messageFor(
            type: state.errorType,
            source: AppErrorSource.profile,
          ),
        );
        return;
      }

      final genderErr = state.fieldErrorText('gender');
      final companyErr = state.fieldErrorText('companyType');
      final jobLevelErr =
          state.fieldErrorText('designation') ??
          state.fieldErrorText('jobLevel');
      final workHoursErr = state.fieldErrorText('workHoursPerDay');
      final wfhErr =
          state.fieldErrorText('wfhSetupAvailable') ??
          state.fieldErrorText('hasWfhSetup');

      setState(() {
        _genderServerError = genderErr;
        _companyTypeServerError = companyErr;
        _jobLevelServerError = jobLevelErr;
        _workHoursServerError = workHoursErr;
        _wfhServerError = wfhErr;
      });

      const knownFields = {
        'gender',
        'companytype',
        'designation',
        'joblevel',
        'workhoursperday',
        'wfhsetupavailable',
        'haswfhsetup',
      };
      final hasUnmatchedKey = state.fieldErrors.keys.any(
        (key) => !knownFields.contains(key.toLowerCase()),
      );
      final hasAnyFieldError =
          genderErr != null ||
          companyErr != null ||
          jobLevelErr != null ||
          workHoursErr != null ||
          wfhErr != null;

      if (hasUnmatchedKey || !hasAnyFieldError) {
        AppToast.showError(
          context,
          state.detail ??
              (state.errorType == AppErrorType.connection
                  ? ErrorCopy.messageFor(
                      type: state.errorType,
                      source: AppErrorSource.profile,
                    )
                  : ProfileCopy.saveErrorMessage),
        );
      }
      return;
    }

    if (state is ProfileSuccess) {
      if (_isSaving) {
        _isSaving = false;
        context.goNamed(AppRoutes.homeName);
      } else {
        setState(() => _applyProfile(state.profile));
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return BlocConsumer<ProfileCubit, ProfileState>(
      listener: _handleProfileState,
      builder: (context, state) {
        final isInitialLoading = state is ProfileLoading && !_isSaving;
        final isSaveLoading = state is ProfileLoading && _isSaving;

        if (isInitialLoading) {
          return SafeArea(
            child: Padding(
              padding: EdgeInsets.all(AppSpacing.pageMargin.w),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  SizedBox(height: AppSpacing.gutterLg.h),
                  const AppShimmerCard(height: 80),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  const AppShimmerCard(height: 120),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  const AppShimmerCard(height: 120),
                ],
              ),
            ),
          );
        }

        return SafeArea(
          child: SingleChildScrollView(
            padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                SizedBox(height: AppSpacing.gutterLg.h),
                Text(
                  'Tell us about\nyour work',
                  style: AppTextStyle.displayLgMobile,
                ),
                SizedBox(height: AppSpacing.gutterSm.h),
                Text(
                  "You'll only do this once. You can edit it any time.",
                  style: AppTextStyle.bodyMd,
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
                Text(
                  'Gender',
                  style: AppTextStyle.labelMd.copyWith(
                    color: AppColors.onSurface,
                  ),
                ),
                SizedBox(height: AppSpacing.gutterSm.h),
                PillToggleSelector<Gender>(
                  options: Gender.values
                      .map((g) => PillToggleOption(value: g, label: g.label))
                      .toList(),
                  selectedValue: _gender,
                  onSelected: (value) => setState(() {
                    _gender = value;
                    _genderServerError = null;
                  }),
                  style: PillToggleStyle.separated,
                ),
                if (_genderServerError != null) ...[
                  SizedBox(height: AppSpacing.gutterXs.h),
                  _FieldErrorText(_genderServerError!),
                ],
                SizedBox(height: AppSpacing.gutterXs.h),
                Text(
                  'Used only to improve your prediction.',
                  style: AppTextStyle.labelSm,
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
                Text(
                  'Company type',
                  style: AppTextStyle.labelMd.copyWith(
                    color: AppColors.onSurface,
                  ),
                ),
                SizedBox(height: AppSpacing.gutterSm.h),
                PillToggleSelector<CompanyType>(
                  options: CompanyType.values
                      .map((c) => PillToggleOption(value: c, label: c.label))
                      .toList(),
                  selectedValue: _companyType,
                  onSelected: (value) => setState(() {
                    _companyType = value;
                    _companyTypeServerError = null;
                  }),
                  style: PillToggleStyle.segmented,
                ),
                if (_companyTypeServerError != null) ...[
                  SizedBox(height: AppSpacing.gutterXs.h),
                  _FieldErrorText(_companyTypeServerError!),
                ],
                SizedBox(height: AppSpacing.gutterLg.h),
                Text(
                  'Job level',
                  style: AppTextStyle.labelMd.copyWith(
                    color: AppColors.onSurface,
                  ),
                ),
                SizedBox(height: AppSpacing.gutterSm.h),
                AppNumberChips(
                  min: AppConfig.jobLevelMin,
                  max: AppConfig.jobLevelMax,
                  selectedValue: _jobLevel,
                  onSelected: (value) => setState(() {
                    _jobLevel = value;
                    _jobLevelServerError = null;
                  }),
                ),
                if (_jobLevelServerError != null) ...[
                  SizedBox(height: AppSpacing.gutterXs.h),
                  _FieldErrorText(_jobLevelServerError!),
                ],
                SizedBox(height: AppSpacing.gutterLg.h),
                Text(
                  'Work hours per day',
                  style: AppTextStyle.labelMd.copyWith(
                    color: AppColors.onSurface,
                  ),
                ),
                SizedBox(height: AppSpacing.gutterSm.h),
                AppTextField(
                  controller: _workHoursController,
                  hintText: 'e.g. 7.5',
                  keyboardType: const TextInputType.numberWithOptions(
                    decimal: true,
                  ),
                  errorText: _workHoursServerError,
                  onChanged: (_) {
                    if (_workHoursServerError != null) {
                      setState(() => _workHoursServerError = null);
                    }
                  },
                ),
                SizedBox(height: AppSpacing.gutterMd.h),
                WfhSetupCard(
                  value: _hasWfhSetup,
                  onChanged: (value) => setState(() {
                    _hasWfhSetup = value;
                    _wfhServerError = null;
                  }),
                ),
                if (_wfhServerError != null) ...[
                  SizedBox(height: AppSpacing.gutterXs.h),
                  _FieldErrorText(_wfhServerError!),
                ],
                SizedBox(height: AppSpacing.gutterXl.h),
                AppButton(
                  label: 'Save profile',
                  isLoading: isSaveLoading,
                  onPressed: _submit,
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
              ],
            ),
          ),
        );
      },
    );
  }
}

class _FieldErrorText extends StatelessWidget {
  const _FieldErrorText(this.message);

  final String message;

  @override
  Widget build(BuildContext context) {
    return Text(
      message,
      style: AppTextStyle.labelSm.copyWith(color: AppColors.increase),
    );
  }
}
