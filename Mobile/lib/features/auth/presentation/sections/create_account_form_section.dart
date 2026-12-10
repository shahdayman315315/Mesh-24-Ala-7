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
import '../../../profile/presentation/cubit/profile_cubit.dart';
import '../cubit/auth_cubit.dart';
import '../cubit/auth_state.dart';
import '../widgets/password_rules_checklist.dart';
import '../widgets/terms_agreement_row.dart';

/// Create-account form section wired to [AuthCubit] with field validation,
/// password confirmation, and terms agreement.
class CreateAccountFormSection extends StatefulWidget {
  const CreateAccountFormSection({super.key});

  @override
  State<CreateAccountFormSection> createState() =>
      _CreateAccountFormSectionState();
}

class _CreateAccountFormSectionState extends State<CreateAccountFormSection> {
  final _formKey = GlobalKey<FormState>();
  final _fullNameController = TextEditingController();
  final _emailController = TextEditingController();
  final _passwordController = TextEditingController();
  final _confirmPasswordController = TextEditingController();

  bool _agreedToTerms = false;
  bool _isEmailAlreadyRegistered = false;
  bool _hasTypedPassword = false;
  bool _hasAttemptedSubmit = false;
  String? _termsError;
  String? _fullNameServerError;
  String? _emailServerError;
  String? _passwordServerError;
  String? _confirmPasswordServerError;

  @override
  void dispose() {
    _fullNameController.dispose();
    _emailController.dispose();
    _passwordController.dispose();
    _confirmPasswordController.dispose();
    super.dispose();
  }

  void _clearServerErrors() {
    if (_isEmailAlreadyRegistered ||
        _fullNameServerError != null ||
        _emailServerError != null ||
        _passwordServerError != null ||
        _confirmPasswordServerError != null) {
      setState(() {
        _isEmailAlreadyRegistered = false;
        _fullNameServerError = null;
        _emailServerError = null;
        _passwordServerError = null;
        _confirmPasswordServerError = null;
      });
    }
  }

  void _submit() {
    _clearServerErrors();
    setState(() {
      _hasAttemptedSubmit = true;
    });
    final isFormValid = _formKey.currentState?.validate() ?? false;
    if (!_agreedToTerms) {
      setState(() {
        _termsError = 'Please agree to the Terms and Privacy Policy.';
      });
    }
    if (!isFormValid || !_agreedToTerms) return;

    FocusScope.of(context).unfocus();
    context.read<AuthCubit>().createAccount(
      fullName: _fullNameController.text.trim(),
      email: _emailController.text.trim(),
      password: _passwordController.text,
      confirmPassword: _confirmPasswordController.text,
    );
  }

  void _handleAuthState(BuildContext context, AuthState state) {
    if (!(ModalRoute.of(context)?.isCurrent ?? true)) return;

    if (state is AuthError) {
      if (state.isEmailAlreadyRegistered) {
        setState(() {
          _emailServerError = state.message;
          _isEmailAlreadyRegistered = true;
        });
        return;
      }

      final fullNameErr = state.fieldErrorText('fullName');
      final emailErr = state.fieldErrorText('email');
      final passwordErr = state.fieldErrorText('password');
      final confirmErr = state.fieldErrorText('confirmPassword');

      setState(() {
        _isEmailAlreadyRegistered = false;
        _fullNameServerError = fullNameErr;
        _emailServerError = emailErr;
        _passwordServerError = passwordErr;
        _confirmPasswordServerError = confirmErr;
      });

      const knownFields = {'fullname', 'email', 'password', 'confirmpassword'};
      final hasUnmatchedKey = state.fieldErrors.keys.any(
        (key) => !knownFields.contains(key.toLowerCase()),
      );
      final hasAnyFieldError =
          fullNameErr != null ||
          emailErr != null ||
          passwordErr != null ||
          confirmErr != null;
      if (hasUnmatchedKey || !hasAnyFieldError) {
        AppToast.showError(context, state.detail ?? state.message);
      }
      return;
    }

    if (state is AuthSuccess && state.user != null) {
      context.read<ProfileCubit>().reset();
      context.goNamed(AppRoutes.workProfileName);
    }
  }

  @override
  Widget build(BuildContext context) {
    return BlocConsumer<AuthCubit, AuthState>(
      listener: _handleAuthState,
      builder: (context, state) {
        final isLoading = state is AuthLoading;

        return SafeArea(
          child: SingleChildScrollView(
            padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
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
                    'Create your account',
                    style: AppTextStyle.headlineLg,
                  ),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  Text(
                    'Your results stay private to you.',
                    style: AppTextStyle.bodyMd,
                  ),
                  SizedBox(height: AppSpacing.gutterLg.h),
                  AppTextField(
                    controller: _fullNameController,
                    label: 'Full name',
                    hintText: 'Sara Ahmed',
                    errorText: _fullNameServerError,
                    textInputAction: TextInputAction.next,
                    enabled: !isLoading,
                    validator: AppValidators.fullName,
                    onChanged: (_) {
                      if (_fullNameServerError != null) {
                        setState(() => _fullNameServerError = null);
                      }
                    },
                  ),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  AppTextField(
                    controller: _emailController,
                    label: 'Work email',
                    hintText: 'sara@company.com',
                    errorText: _emailServerError,
                    keyboardType: TextInputType.emailAddress,
                    textInputAction: TextInputAction.next,
                    enabled: !isLoading,
                    validator: AppValidators.email,
                    onChanged: (_) {
                      if (_emailServerError != null ||
                          _isEmailAlreadyRegistered) {
                        setState(() {
                          _emailServerError = null;
                          _isEmailAlreadyRegistered = false;
                        });
                      }
                    },
                  ),
                  if (_isEmailAlreadyRegistered) ...[
                    SizedBox(height: AppSpacing.gutterXs.h),
                    GestureDetector(
                      onTap: isLoading
                          ? null
                          : () => context.goNamed(
                              AppRoutes.signInName,
                              extra: _emailController.text.trim(),
                            ),
                      child: Text(
                        'Sign in instead',
                        style: AppTextStyle.labelMd.copyWith(
                          color: AppColors.primary,
                          fontWeight: FontWeight.w600,
                        ),
                      ),
                    ),
                  ],
                  SizedBox(height: AppSpacing.gutterMd.h),
                  AppTextField(
                    controller: _passwordController,
                    label: 'Password',
                    hintText: '••••••••',
                    errorText: _passwordServerError,
                    obscureText: true,
                    textInputAction: TextInputAction.next,
                    enabled: !isLoading,
                    validator: AppValidators.strongPassword,
                    onChanged: (value) {
                      setState(() {
                        if (value.isNotEmpty) {
                          _hasTypedPassword = true;
                        }
                        _passwordServerError = null;
                      });
                    },
                  ),
                  AnimatedSize(
                    duration: const Duration(milliseconds: 220),
                    curve: Curves.easeInOut,
                    alignment: Alignment.topCenter,
                    child: (_hasTypedPassword || _hasAttemptedSubmit)
                        ? Padding(
                            padding: EdgeInsets.only(top: AppSpacing.gutterSm.h),
                            child: AnimatedOpacity(
                              duration: const Duration(milliseconds: 200),
                              opacity:
                                  (_hasTypedPassword || _hasAttemptedSubmit)
                                  ? 1.0
                                  : 0.0,
                              child: PasswordRulesChecklist(
                                password: _passwordController.text,
                                showErrors: _hasAttemptedSubmit,
                              ),
                            ),
                          )
                        : const SizedBox.shrink(),
                  ),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  AppTextField(
                    controller: _confirmPasswordController,
                    label: 'Confirm password',
                    hintText: '••••••••',
                    errorText: _confirmPasswordServerError,
                    obscureText: true,
                    textInputAction: TextInputAction.done,
                    enabled: !isLoading,
                    validator: (value) => AppValidators.confirmPassword(
                      value,
                      _passwordController.text,
                    ),
                    onChanged: (_) {
                      if (_confirmPasswordServerError != null) {
                        setState(() {
                          _confirmPasswordServerError = null;
                        });
                      }
                    },
                    onFieldSubmitted: (_) => _submit(),
                  ),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  TermsAgreementRow(
                    agreed: _agreedToTerms,
                    enabled: !isLoading,
                    errorText: _termsError,
                    onChanged: (value) {
                      setState(() {
                        _agreedToTerms = value;
                        if (value) _termsError = null;
                      });
                    },
                  ),
                  SizedBox(height: AppSpacing.gutterLg.h),
                  AppButton(
                    label: 'Create account',
                    isLoading: isLoading,
                    onPressed: _submit,
                  ),
                  SizedBox(height: AppSpacing.gutterLg.h),
                  Center(
                    child: Wrap(
                      alignment: WrapAlignment.center,
                      crossAxisAlignment: WrapCrossAlignment.center,
                      children: [
                        Text(
                          'Already have an account? ',
                          style: AppTextStyle.bodyMd,
                        ),
                        GestureDetector(
                          onTap: isLoading ? null : () => context.pop(),
                          child: Text(
                            'Sign in',
                            style: AppTextStyle.labelMd.copyWith(
                              color: AppColors.onSurface,
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                  SizedBox(height: AppSpacing.gutterLg.h),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}
