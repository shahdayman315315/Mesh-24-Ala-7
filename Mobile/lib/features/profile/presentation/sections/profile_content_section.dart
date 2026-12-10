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
import '../../../../core/widgets/app_empty_state_widget.dart';
import '../../../../core/widgets/app_toast.dart';
import '../../../auth/presentation/cubit/auth_cubit.dart';
import '../../../auth/presentation/cubit/auth_state.dart';
import '../../domain/constants/profile_copy.dart';
import '../../domain/entities/user_profile_entity.dart';
import '../../domain/entities/work_profile_entity.dart';
import '../cubit/profile_cubit.dart';
import '../cubit/profile_state.dart';
import '../widgets/profile_header.dart';
import '../widgets/profile_privacy_card.dart';
import '../widgets/profile_shimmer.dart';
import '../widgets/work_profile_editor.dart';
import '../widgets/work_profile_summary_card.dart';

/// Connects [AuthCubit] and [ProfileCubit] to the Profile screen UI.
class ProfileContentSection extends StatefulWidget {
  const ProfileContentSection({super.key});

  @override
  State<ProfileContentSection> createState() => _ProfileContentSectionState();
}

class _ProfileContentSectionState extends State<ProfileContentSection> {
  static const WorkProfileEntity _fallbackProfile = WorkProfileEntity(
    gender: Gender.female,
    companyType: CompanyType.service,
    jobLevel: AppConfig.defaultJobLevel,
    workHoursPerDay: AppConfig.defaultWorkHours,
    hasWfhSetup: true,
  );

  bool _isEditing = false;
  bool _isSaving = false;
  bool _isSigningOut = false;
  WorkProfileEntity? _lastLoadedProfile;
  UserProfileEntity? _lastLoadedUserProfile;

  Gender _gender = Gender.female;
  CompanyType _companyType = CompanyType.service;
  int _jobLevel = AppConfig.defaultJobLevel;
  double _workHoursPerDay = AppConfig.defaultWorkHours;
  bool _hasWfhSetup = true;
  final _workHoursController = TextEditingController();

  String? _genderServerError;
  String? _companyTypeServerError;
  String? _jobLevelServerError;
  String? _workHoursServerError;
  String? _wfhServerError;

  @override
  void initState() {
    super.initState();
    final cubit = context.read<ProfileCubit>();
    if (cubit.state is ProfileSuccess) {
      final success = cubit.state as ProfileSuccess;
      _lastLoadedProfile = success.profile;
      _lastLoadedUserProfile = success.userProfile;
    } else if (cubit.state is ProfileEmpty) {
      _lastLoadedUserProfile = (cubit.state as ProfileEmpty).userProfile;
    } else if (cubit.cachedUserProfile != null) {
      _lastLoadedUserProfile = cubit.cachedUserProfile;
    }
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!mounted) return;
      if (cubit.state is ProfileInitial) {
        cubit.loadProfile();
      }
    });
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

  void _clearServerErrors() {
    _genderServerError = null;
    _companyTypeServerError = null;
    _jobLevelServerError = null;
    _workHoursServerError = null;
    _wfhServerError = null;
  }

  void _startEditing(WorkProfileEntity profile) {
    setState(() {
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
      _clearServerErrors();
      _isEditing = true;
    });
  }

  void _cancelEditing() {
    setState(() {
      _clearServerErrors();
      _isEditing = false;
    });
  }

  bool _hasChanges(WorkProfileEntity current) {
    return _gender != current.gender ||
        _companyType != current.companyType ||
        _jobLevel != current.jobLevel ||
        _workHoursPerDay != current.workHoursPerDay ||
        _hasWfhSetup != current.hasWfhSetup;
  }

  bool get _isDraftValid =>
      AppValidators.jobLevel(_jobLevel) == null &&
      AppValidators.workHoursText(_workHoursController.text) == null;

  void _saveProfile() {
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

    setState(() {
      _clearServerErrors();
      _isSaving = true;
    });
    context.read<ProfileCubit>().updateProfile(
      WorkProfileEntity(
        gender: _gender,
        companyType: _companyType,
        jobLevel: _jobLevel,
        workHoursPerDay: _workHoursPerDay,
        hasWfhSetup: _hasWfhSetup,
      ),
    );
  }

  Future<void> _confirmSignOut() async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (_) => const _SignOutConfirmDialog(),
    );

    if (confirmed != true || !mounted) return;
    setState(() => _isSigningOut = true);
    context.read<AuthCubit>().signOut();
  }

  @override
  Widget build(BuildContext context) {
    final profileCubit = context.watch<ProfileCubit>();
    final profileState = profileCubit.state;
    final userProfile = switch (profileState) {
      ProfileSuccess(:final userProfile) => userProfile,
      ProfileEmpty(:final userProfile) => userProfile,
      _ => _lastLoadedUserProfile ?? profileCubit.cachedUserProfile,
    };
    final rawName = userProfile?.fullName.trim() ?? '';
    final fullName = rawName.isEmpty ? 'there' : rawName;
    final email = userProfile?.email.trim() ?? '';
    final initial = rawName.isEmpty ? 'M' : rawName[0].toUpperCase();

    return MultiBlocListener(
      listeners: [
        BlocListener<ProfileCubit, ProfileState>(
          listener: (context, state) {
            if (state is ProfileSuccess) {
              _lastLoadedProfile = state.profile;
              if (state.userProfile != null) {
                _lastLoadedUserProfile = state.userProfile;
              }
              if (_isSaving) {
                setState(() {
                  _clearServerErrors();
                  _isSaving = false;
                  _isEditing = false;
                });
                AppToast.showSuccess(context, ProfileCopy.savedConfirmation);
              }
            } else if (state is ProfileEmpty && state.userProfile != null) {
              _lastLoadedUserProfile = state.userProfile;
            } else if (state is ProfileError && _isSaving) {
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
                _isSaving = false;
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
            }
          },
        ),
        BlocListener<AuthCubit, AuthState>(
          listener: (context, state) {
            if (!_isSigningOut) return;
            if (state is AuthEmpty) {
              setState(() => _isSigningOut = false);
              context.read<ProfileCubit>().reset();
              context.goNamed(AppRoutes.signInName);
            } else if (state is AuthError) {
              setState(() => _isSigningOut = false);
              AppToast.showError(context, state.message);
            }
          },
        ),
      ],
      child: BlocBuilder<ProfileCubit, ProfileState>(
        builder: (context, state) {
          final isInitialLoading =
              state is ProfileInitial || (state is ProfileLoading && !_isSaving);
          if (isInitialLoading) {
            return const ProfileShimmer();
          }

          if (state is ProfileError && _lastLoadedProfile == null) {
            return AppEmptyStateWidget(
              icon: ErrorCopy.iconForType(state.errorType),
              iconBackgroundColor: AppColors.increaseSoft,
              iconColor: AppColors.increase,
              title: ErrorCopy.titleFor(
                type: state.errorType,
                source: AppErrorSource.profile,
              ),
              description: ErrorCopy.messageFor(
                type: state.errorType,
                source: AppErrorSource.profile,
              ),
              primaryButtonLabel: ErrorCopy.tryAgainLabel,
              onPrimaryPressed: () =>
                  context.read<ProfileCubit>().loadProfile(forceRefresh: true),
            );
          }

          final currentProfile = state is ProfileSuccess
              ? state.profile
              : (_lastLoadedProfile ?? _fallbackProfile);
          final canSave =
              _hasChanges(currentProfile) && _isDraftValid && !_isSaving;

          return SingleChildScrollView(
            padding: EdgeInsets.all(AppSpacing.pageMargin.w),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                ProfileHeader(
                  fullName: fullName,
                  email: email,
                  initial: initial,
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
                _SectionHeaderRow(
                  title: ProfileCopy.workProfileTitle,
                  actionLabel: _isEditing
                      ? ProfileCopy.cancelLabel
                      : ProfileCopy.editLabel,
                  onActionTap: _isEditing
                      ? _cancelEditing
                      : () => _startEditing(currentProfile),
                ),
                SizedBox(height: AppSpacing.gutterSm.h),
                if (_isEditing)
                  WorkProfileEditor(
                    gender: _gender,
                    companyType: _companyType,
                    jobLevel: _jobLevel,
                    workHoursController: _workHoursController,
                    hasWfhSetup: _hasWfhSetup,
                    canSave: canSave,
                    isSaving: _isSaving,
                    genderError: _genderServerError,
                    companyTypeError: _companyTypeServerError,
                    jobLevelError: _jobLevelServerError,
                    workHoursError: _workHoursServerError,
                    wfhError: _wfhServerError,
                    onGenderChanged: (v) => setState(() {
                      _gender = v;
                      _genderServerError = null;
                    }),
                    onCompanyTypeChanged: (v) => setState(() {
                      _companyType = v;
                      _companyTypeServerError = null;
                    }),
                    onJobLevelChanged: (v) => setState(() {
                      _jobLevel = v;
                      _jobLevelServerError = null;
                    }),
                    onWorkHoursChanged: (v) => setState(() {
                      final parsed = double.tryParse(v.trim());
                      if (parsed != null) {
                        _workHoursPerDay = parsed;
                      }
                      _workHoursServerError = AppValidators.workHoursText(v);
                    }),
                    onWfhChanged: (v) => setState(() {
                      _hasWfhSetup = v;
                      _wfhServerError = null;
                    }),
                    onSave: _saveProfile,
                  )
                else
                  WorkProfileSummaryCard(profile: currentProfile),
                SizedBox(height: AppSpacing.gutterSm.h),
                Text(
                  ProfileCopy.futureEstimatesNote,
                  style: AppTextStyle.labelSm,
                ),
                SizedBox(height: AppSpacing.gutterLg.h),
                Text(ProfileCopy.privacyTitle, style: AppTextStyle.headlineMd),
                SizedBox(height: AppSpacing.gutterSm.h),
                const ProfilePrivacyCard(),
                SizedBox(height: AppSpacing.gutterLg.h),
                Center(
                  child: TextButton(
                    onPressed: _isSigningOut ? null : _confirmSignOut,
                    child: Text(
                      ProfileCopy.signOutLabel,
                      style: AppTextStyle.labelMd.copyWith(
                        color: AppColors.onSurfaceVariant,
                      ),
                    ),
                  ),
                ),
                SizedBox(height: AppSpacing.gutterMd.h),
              ],
            ),
          );
        },
      ),
    );
  }
}

class _SectionHeaderRow extends StatelessWidget {
  const _SectionHeaderRow({
    required this.title,
    required this.actionLabel,
    required this.onActionTap,
  });

  final String title;
  final String actionLabel;
  final VoidCallback onActionTap;

  @override
  Widget build(BuildContext context) {
    return Row(
      mainAxisAlignment: MainAxisAlignment.spaceBetween,
      children: [
        Text(title, style: AppTextStyle.headlineMd),
        TextButton(
          onPressed: onActionTap,
          child: Text(
            actionLabel,
            style: AppTextStyle.labelMd.copyWith(color: AppColors.primary),
          ),
        ),
      ],
    );
  }
}

class _SignOutConfirmDialog extends StatelessWidget {
  const _SignOutConfirmDialog();

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      backgroundColor: AppColors.surfaceCard,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(AppRadius.xl.r),
        side: const BorderSide(color: AppColors.outlineVariant, width: 1),
      ),
      title: Text(ProfileCopy.signOutDialogTitle, style: AppTextStyle.titleMd),
      content: Text(
        ProfileCopy.signOutDialogMessage,
        style: AppTextStyle.bodyMd,
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(false),
          child: Text(
            ProfileCopy.cancelLabel,
            style: AppTextStyle.labelMd.copyWith(
              color: AppColors.onSurfaceVariant,
            ),
          ),
        ),
        TextButton(
          onPressed: () => Navigator.of(context).pop(true),
          child: Text(
            ProfileCopy.signOutLabel,
            style: AppTextStyle.labelMd.copyWith(
              color: AppColors.increase,
              fontWeight: FontWeight.w600,
            ),
          ),
        ),
      ],
    );
  }
}
