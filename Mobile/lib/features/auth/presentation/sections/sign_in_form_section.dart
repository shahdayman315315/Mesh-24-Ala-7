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
import '../../../../core/widgets/app_text_field.dart';
import '../../../../core/widgets/app_toast.dart';
import '../../../profile/presentation/cubit/profile_cubit.dart';
import '../../../profile/presentation/cubit/profile_state.dart';
import '../cubit/auth_cubit.dart';
import '../cubit/auth_state.dart';
import '../widgets/brand_logo_badge.dart';

/// Sign-in form section wired to [AuthCubit] for validation, submission,
/// error feedback, and post-auth routing.
class SignInFormSection extends StatefulWidget {
  const SignInFormSection({super.key, this.initialEmail});

  final String? initialEmail;

  @override
  State<SignInFormSection> createState() => _SignInFormSectionState();
}

class _SignInFormSectionState extends State<SignInFormSection> {
  final _formKey = GlobalKey<FormState>();
  late final TextEditingController _emailController;
  final _passwordController = TextEditingController();

  String? _emailServerError;
  String? _passwordServerError;
  bool _awaitingProfileCheck = false;

  @override
  void initState() {
    super.initState();
    _emailController = TextEditingController(text: widget.initialEmail ?? '');
  }

  @override
  void dispose() {
    _emailController.dispose();
    _passwordController.dispose();
    super.dispose();
  }

  void _clearServerErrors() {
    if (_emailServerError != null || _passwordServerError != null) {
      setState(() {
        _emailServerError = null;
        _passwordServerError = null;
      });
    }
  }

  void _submit() {
    _clearServerErrors();
    if (!(_formKey.currentState?.validate() ?? false)) return;
    FocusScope.of(context).unfocus();
    context.read<AuthCubit>().signIn(
      email: _emailController.text.trim(),
      password: _passwordController.text,
    );
  }

  void _handleAuthState(BuildContext context, AuthState state) {
    if (!(ModalRoute.of(context)?.isCurrent ?? true)) return;

    if (state is AuthError) {
      final emailErr = state.fieldError('email');
      final passwordErr = state.fieldError('password');

      setState(() {
        _emailServerError = emailErr;
        _passwordServerError = passwordErr;
      });

      if (emailErr == null && passwordErr == null) {
        AppToast.showError(context, state.message);
      }
      return;
    }

    if (state is AuthSuccess && state.user != null) {
      setState(() => _awaitingProfileCheck = true);
      context.read<ProfileCubit>().loadProfile(forceRefresh: true);
    }
  }

  void _handleProfileState(BuildContext context, ProfileState state) {
    if (!(ModalRoute.of(context)?.isCurrent ?? true)) return;
    if (!_awaitingProfileCheck) return;

    if (state is ProfileSuccess) {
      setState(() => _awaitingProfileCheck = false);
      context.goNamed(AppRoutes.homeName);
    } else if (state is ProfileEmpty) {
      setState(() => _awaitingProfileCheck = false);
      context.goNamed(AppRoutes.workProfileName);
    } else if (state is ProfileError) {
      setState(() => _awaitingProfileCheck = false);
      AppToast.showError(
        context,
        ErrorCopy.messageFor(
          type: state.errorType,
          source: AppErrorSource.profile,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return MultiBlocListener(
      listeners: [
        BlocListener<AuthCubit, AuthState>(listener: _handleAuthState),
        BlocListener<ProfileCubit, ProfileState>(listener: _handleProfileState),
      ],
      child: BlocBuilder<AuthCubit, AuthState>(
        builder: (context, state) {
          final isLoading = state is AuthLoading || _awaitingProfileCheck;

        return SafeArea(
          child: SingleChildScrollView(
            padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
            child: Form(
              key: _formKey,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  SizedBox(height: 56.h),
                  Row(
                    children: [
                      const BrandLogoBadge(
                        size: 36,
                        borderRadius: AppRadius.md,
                        backgroundColor: AppColors.primary,
                        iconColor: AppColors.accent,
                      ),
                      SizedBox(width: AppSpacing.gutterSm.w),
                      Text(
                        AppConfig.appName,
                        style: AppTextStyle.titleMd.copyWith(
                          color: AppColors.onSurface,
                        ),
                      ),
                    ],
                  ),
                  SizedBox(height: AppSpacing.gutterLg.h),
                  Text(
                    'Good to see you\nagain.',
                    style: AppTextStyle.displayLg,
                  ),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  Text(
                    'Sign in to check in on your workload.',
                    style: AppTextStyle.bodyMd,
                  ),
                  SizedBox(height: AppSpacing.gutterXl.h),
                  AppTextField(
                    controller: _emailController,
                    label: 'Work email',
                    hintText: 'name@company.com',
                    errorText: _emailServerError,
                    keyboardType: TextInputType.emailAddress,
                    textInputAction: TextInputAction.next,
                    enabled: !isLoading,
                    validator: AppValidators.email,
                    onChanged: (_) {
                      if (_emailServerError != null) {
                        setState(() => _emailServerError = null);
                      }
                    },
                  ),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  AppTextField(
                    controller: _passwordController,
                    label: 'Password',
                    hintText: '••••••••••',
                    errorText: _passwordServerError,
                    obscureText: true,
                    textInputAction: TextInputAction.done,
                    enabled: !isLoading,
                    validator: AppValidators.password,
                    onChanged: (_) {
                      if (_passwordServerError != null) {
                        setState(() => _passwordServerError = null);
                      }
                    },
                    onFieldSubmitted: (_) => _submit(),
                  ),
                  SizedBox(height: AppSpacing.gutterSm.h),
                  Align(
                    alignment: Alignment.centerRight,
                    child: TextButton(
                      onPressed: isLoading
                          ? null
                          : () => context.pushNamed(AppRoutes.forgotPasswordName),
                      child: Text(
                        'Forgot password?',
                        style: AppTextStyle.labelMd.copyWith(
                          color: AppColors.onSurfaceVariant,
                        ),
                      ),
                    ),
                  ),
                  SizedBox(height: AppSpacing.gutterMd.h),
                  AppButton(
                    label: 'Sign in',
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
                          'New to ${AppConfig.appName}? ',
                          style: AppTextStyle.bodyMd,
                        ),
                        GestureDetector(
                          onTap: isLoading
                              ? null
                              : () => context.pushNamed(
                                  AppRoutes.createAccountName,
                                ),
                          child: Text(
                            'Create an account',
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
      ),
    );
  }
}
