import 'dart:async';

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
import '../../../../core/widgets/app_card.dart';
import '../../../../core/widgets/app_toast.dart';
import '../cubit/auth_cubit.dart';
import '../cubit/auth_state.dart';
import '../widgets/otp_code_input.dart';

/// OTP verification section with 6-digit input, 5-minute expiry countdown,
/// and 60-second resend cooldown.
class VerifyResetOtpSection extends StatefulWidget {
  const VerifyResetOtpSection({super.key});

  @override
  State<VerifyResetOtpSection> createState() => _VerifyResetOtpSectionState();
}

class _VerifyResetOtpSectionState extends State<VerifyResetOtpSection> {
  static const int _expiryDurationSeconds = 300;
  static const int _resendCooldownSeconds = 60;

  final _formKey = GlobalKey<FormState>();
  final _otpController = TextEditingController();

  Timer? _countdownTimer;
  int _expirySecondsRemaining = _expiryDurationSeconds;
  int _resendSecondsRemaining = _resendCooldownSeconds;
  String? _otpServerError;

  @override
  void initState() {
    super.initState();
    _startTimers();
  }

  @override
  void dispose() {
    _countdownTimer?.cancel();
    _otpController.dispose();
    super.dispose();
  }

  void _startTimers() {
    _countdownTimer?.cancel();
    setState(() {
      _expirySecondsRemaining = _expiryDurationSeconds;
      _resendSecondsRemaining = _resendCooldownSeconds;
    });

    _countdownTimer = Timer.periodic(const Duration(seconds: 1), (timer) {
      if (!mounted) {
        timer.cancel();
        return;
      }

      if (_expirySecondsRemaining == 0 && _resendSecondsRemaining == 0) {
        timer.cancel();
        return;
      }

      setState(() {
        if (_expirySecondsRemaining > 0) {
          _expirySecondsRemaining--;
        }
        if (_resendSecondsRemaining > 0) {
          _resendSecondsRemaining--;
        }
      });
    });
  }

  String _formatMinutesSeconds(int totalSeconds) {
    final minutes = (totalSeconds ~/ 60).toString().padLeft(2, '0');
    final seconds = (totalSeconds % 60).toString().padLeft(2, '0');
    return '$minutes:$seconds';
  }

  void _submit() {
    if (_otpServerError != null) {
      setState(() => _otpServerError = null);
    }
    if (!(_formKey.currentState?.validate() ?? false)) return;
    FocusScope.of(context).unfocus();
    context.read<AuthCubit>().verifyResetOtp(otp: _otpController.text.trim());
  }

  void _resendCode() {
    final email = context.read<AuthCubit>().resetEmail;
    if (email == null || email.isEmpty) {
      AppToast.showError(
        context,
        'Please enter your email and request a new code.',
      );
      return;
    }
    FocusScope.of(context).unfocus();
    context.read<AuthCubit>().forgotPassword(email: email, isResend: true);
  }

  void _handleBack() {
    context.read<AuthCubit>().clearResetOtp();
    context.pop();
  }

  void _handleAuthState(BuildContext context, AuthState state) {
    if (!(ModalRoute.of(context)?.isCurrent ?? true)) return;

    if (state is AuthError) {
      final otpErr = state.fieldErrorText('otp');
      if (otpErr != null) {
        setState(() => _otpServerError = otpErr);
      } else {
        AppToast.showError(context, state.detail ?? state.message);
      }
      return;
    }

    if (state is ForgotPasswordCodeSent && state.isResend) {
      _otpController.clear();
      setState(() => _otpServerError = null);
      _startTimers();
      AppToast.showInfo(context, 'A new verification code has been sent.');
      return;
    }

    if (state is ResetOtpVerified) {
      context.pushNamed(AppRoutes.resetPasswordName);
    }
  }

  @override
  Widget build(BuildContext context) {
    final email = context.read<AuthCubit>().resetEmail ?? '';

    return BlocConsumer<AuthCubit, AuthState>(
      listener: _handleAuthState,
      builder: (context, state) {
        final isLoading = state is AuthLoading;
        final canResend = !isLoading && _resendSecondsRemaining == 0;
        final isExpired = _expirySecondsRemaining == 0;

        return PopScope(
          canPop: !isLoading,
          onPopInvokedWithResult: (didPop, _) {
            if (didPop) {
              context.read<AuthCubit>().clearResetOtp();
            }
          },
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
                      onPressed: isLoading ? null : _handleBack,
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
                      'Check your email',
                      style: AppTextStyle.headlineLg,
                    ),
                    SizedBox(height: AppSpacing.gutterSm.h),
                    Text(
                      email.isNotEmpty
                          ? 'Enter the 6-digit verification code sent to $email.'
                          : 'Enter the 6-digit verification code sent to your email.',
                      style: AppTextStyle.bodyMd,
                    ),
                    SizedBox(height: AppSpacing.gutterXl.h),
                    OtpCodeInput(
                      controller: _otpController,
                      enabled: !isLoading,
                      errorText: _otpServerError,
                      validator: AppValidators.otp,
                      onChanged: (_) {
                        if (_otpServerError != null) {
                          setState(() => _otpServerError = null);
                        }
                      },
                      onSubmitted: (_) {
                        if (!isLoading) _submit();
                      },
                    ),
                    SizedBox(height: AppSpacing.gutterMd.h),
                    AppCard(
                      child: Row(
                        children: [
                          Icon(
                            isExpired
                                ? Icons.timer_off_outlined
                                : Icons.timer_outlined,
                            color: isExpired
                                ? AppColors.increase
                                : AppColors.onSurfaceVariant,
                            size: 18.sp,
                          ),
                          SizedBox(width: AppSpacing.gutterSm.w),
                          Expanded(
                            child: Text(
                              isExpired
                                  ? 'Code expired. Request a new code below.'
                                  : 'Code expires in ${_formatMinutesSeconds(_expirySecondsRemaining)}',
                              style: AppTextStyle.bodyMd.copyWith(
                                color: isExpired
                                    ? AppColors.increase
                                    : AppColors.onSurfaceVariant,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ),
                    SizedBox(height: AppSpacing.gutterLg.h),
                    AppButton(
                      label: 'Verify',
                      isLoading: isLoading,
                      onPressed: isLoading ? null : _submit,
                    ),
                    SizedBox(height: AppSpacing.gutterMd.h),
                    Center(
                      child: TextButton(
                        onPressed: canResend ? _resendCode : null,
                        child: Text(
                          _resendSecondsRemaining > 0
                              ? 'Resend Code (${_formatMinutesSeconds(_resendSecondsRemaining)})'
                              : 'Resend Code',
                          style: AppTextStyle.labelMd.copyWith(
                            color: canResend
                                ? AppColors.primary
                                : AppColors.onSurfaceVariant,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                      ),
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
