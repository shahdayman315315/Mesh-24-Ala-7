import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/utils/app_validators.dart';
import '../../../../core/widgets/app_button.dart';
import '../../../../core/widgets/app_text_field.dart';
import '../../../../core/widgets/app_toast.dart';
import '../cubit/auth_cubit.dart';
import '../cubit/auth_state.dart';
import '../widgets/password_rules_checklist.dart';

/// New-password form section for completing the Email OTP password reset flow.
class ResetPasswordFormSection extends StatefulWidget {
  const ResetPasswordFormSection({super.key});

  @override
  State<ResetPasswordFormSection> createState() =>
      _ResetPasswordFormSectionState();
}

class _ResetPasswordFormSectionState extends State<ResetPasswordFormSection> {
  final _formKey = GlobalKey<FormState>();
  final _newPasswordController = TextEditingController();
  final _confirmPasswordController = TextEditingController();

  bool _hasTypedPassword = false;
  bool _hasAttemptedSubmit = false;
  String? _newPasswordServerError;
  String? _confirmPasswordServerError;

  @override
  void dispose() {
    _newPasswordController.dispose();
    _confirmPasswordController.dispose();
    super.dispose();
  }

  void _clearServerErrors() {
    if (_newPasswordServerError != null || _confirmPasswordServerError != null) {
      setState(() {
        _newPasswordServerError = null;
        _confirmPasswordServerError = null;
      });
    }
  }

  void _submit() {
    _clearServerErrors();
    setState(() {
      _hasAttemptedSubmit = true;
    });
    if (!(_formKey.currentState?.validate() ?? false)) return;

    FocusScope.of(context).unfocus();
    context.read<AuthCubit>().resetPassword(
      newPassword: _newPasswordController.text,
      confirmNewPassword: _confirmPasswordController.text,
    );
  }

  void _handleAuthState(BuildContext context, AuthState state) {
    if (!(ModalRoute.of(context)?.isCurrent ?? true)) return;

    if (state is AuthError) {
      final newPasswordErr =
          state.fieldErrorText('newPassword') ??
          state.fieldErrorText('password');
      final confirmErr =
          state.fieldErrorText('confirmNewPassword') ??
          state.fieldErrorText('confirmPassword');

      setState(() {
        _newPasswordServerError = newPasswordErr;
        _confirmPasswordServerError = confirmErr;
      });

      const knownFields = {
        'newpassword',
        'password',
        'confirmnewpassword',
        'confirmpassword',
      };
      final hasUnmatchedKey = state.fieldErrors.keys.any(
        (key) => !knownFields.contains(key.toLowerCase()),
      );
      final hasAnyFieldError = newPasswordErr != null || confirmErr != null;
      if (hasUnmatchedKey || !hasAnyFieldError) {
        AppToast.showError(context, state.detail ?? state.message);
      }
      return;
    }

    if (state is PasswordResetSuccess) {
      AppToast.showSuccess(context, 'Password reset successful');
      context.goNamed(AppRoutes.signInName);
    }
  }

  @override
  Widget build(BuildContext context) {
    return BlocConsumer<AuthCubit, AuthState>(
      listener: _handleAuthState,
      builder: (context, state) {
        final isLoading = state is AuthLoading;

        return PopScope(
          canPop: !isLoading,
          child: SafeArea(
            child: SingleChildScrollView(
              padding: EdgeInsets.symmetric(
                horizontal: AppSpacing.pageMargin.w,
              ),
              child: Form(
                key: _formKey,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    SizedBox(height: AppSpacing.gutterSm.h),
                    IconButton(
                      onPressed: isLoading ? null : () => context.pop(),
                      padding: EdgeInsets.zero,
                      constraints: const BoxConstraints(),
                      icon: Icon(
                        Icons.arrow_back,
                        color: AppColors.primary,
                        size: 22.sp,
                      ),
                    ),
                    SizedBox(height: AppSpacing.gutterLg.h),
                    Text(
                      'Create a new password',
                      style: AppTextStyle.headlineLg,
                    ),
                    SizedBox(height: AppSpacing.gutterSm.h),
                    Text(
                      'Choose a strong password for your account.',
                      style: AppTextStyle.bodyMd,
                    ),
                    SizedBox(height: AppSpacing.gutterXl.h),
                    AppTextField(
                      controller: _newPasswordController,
                      label: 'New password',
                      hintText: '••••••••',
                      errorText: _newPasswordServerError,
                      obscureText: true,
                      textInputAction: TextInputAction.next,
                      enabled: !isLoading,
                      validator: AppValidators.strongPassword,
                      onChanged: (value) {
                        setState(() {
                          if (value.isNotEmpty) {
                            _hasTypedPassword = true;
                          }
                          _newPasswordServerError = null;
                        });
                      },
                    ),
                    AnimatedSize(
                      duration: const Duration(milliseconds: 220),
                      curve: Curves.easeInOut,
                      alignment: Alignment.topCenter,
                      child: (_hasTypedPassword || _hasAttemptedSubmit)
                          ? Padding(
                              padding: EdgeInsets.only(
                                top: AppSpacing.gutterSm.h,
                              ),
                              child: AnimatedOpacity(
                                duration: const Duration(milliseconds: 200),
                                opacity:
                                    (_hasTypedPassword || _hasAttemptedSubmit)
                                    ? 1.0
                                    : 0.0,
                                child: PasswordRulesChecklist(
                                  password: _newPasswordController.text,
                                  showErrors: _hasAttemptedSubmit,
                                ),
                              ),
                            )
                          : const SizedBox.shrink(),
                    ),
                    SizedBox(height: AppSpacing.gutterMd.h),
                    AppTextField(
                      controller: _confirmPasswordController,
                      label: 'Confirm new password',
                      hintText: '••••••••',
                      errorText: _confirmPasswordServerError,
                      obscureText: true,
                      textInputAction: TextInputAction.done,
                      enabled: !isLoading,
                      validator: (value) => AppValidators.confirmPassword(
                        value,
                        _newPasswordController.text,
                      ),
                      onChanged: (_) {
                        if (_confirmPasswordServerError != null) {
                          setState(() => _confirmPasswordServerError = null);
                        }
                      },
                      onFieldSubmitted: (_) => _submit(),
                    ),
                    SizedBox(height: AppSpacing.gutterXl.h),
                    AppButton(
                      label: 'Reset password',
                      isLoading: isLoading,
                      onPressed: isLoading ? null : _submit,
                    ),
                    SizedBox(height: AppSpacing.gutterLg.h),
                  ],
                ),
              ),
            ),
          ),
        );
      },
    );
  }
}
