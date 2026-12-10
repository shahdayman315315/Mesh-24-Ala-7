import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../profile/presentation/cubit/profile_cubit.dart';
import '../../../profile/presentation/cubit/profile_state.dart';
import '../cubit/auth_cubit.dart';
import '../cubit/auth_state.dart';
import '../widgets/brand_logo_badge.dart';

/// Splash content section that triggers session/onboarding resolution
/// and navigates according to [AuthCubit] and [ProfileCubit] state.
class SplashContentSection extends StatefulWidget {
  const SplashContentSection({super.key});

  @override
  State<SplashContentSection> createState() => _SplashContentSectionState();
}

class _SplashContentSectionState extends State<SplashContentSection> {
  bool _awaitingProfileCheck = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) {
        context.read<AuthCubit>().resolveSplash();
      }
    });
  }

  void _handleAuthState(BuildContext context, AuthState state) {
    if (state is AuthEmpty) {
      if (state.shouldShowOnboarding) {
        context.goNamed(AppRoutes.onboardingName);
      } else {
        context.goNamed(AppRoutes.signInName);
      }
      return;
    }

    if (state is AuthSuccess) {
      final user = state.user;
      if (user == null) {
        context.goNamed(AppRoutes.signInName);
      } else {
        _awaitingProfileCheck = true;
        context.read<ProfileCubit>().loadProfile(forceRefresh: true);
      }
      return;
    }

    if (state is AuthError) {
      context.goNamed(AppRoutes.signInName);
    }
  }

  void _handleProfileState(BuildContext context, ProfileState state) {
    if (!_awaitingProfileCheck) return;

    if (state is ProfileSuccess) {
      _awaitingProfileCheck = false;
      context.goNamed(AppRoutes.homeName);
    } else if (state is ProfileEmpty) {
      _awaitingProfileCheck = false;
      context.goNamed(AppRoutes.workProfileName);
    } else if (state is ProfileError) {
      _awaitingProfileCheck = false;
      context.goNamed(AppRoutes.signInName);
    }
  }

  @override
  Widget build(BuildContext context) {
    return MultiBlocListener(
      listeners: [
        BlocListener<AuthCubit, AuthState>(listener: _handleAuthState),
        BlocListener<ProfileCubit, ProfileState>(listener: _handleProfileState),
      ],
      child: Center(
        child: Padding(
          padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const BrandLogoBadge(),
              SizedBox(height: AppSpacing.gutterLg.h),
              Text(
                AppConfig.appName,
                style: AppTextStyle.displayLg.copyWith(
                  color: AppColors.surfaceWhite,
                ),
              ),
              SizedBox(height: AppSpacing.gutterSm.h),
              Text(
                'A calm weekly check-in for\nyour workload',
                textAlign: TextAlign.center,
                style: AppTextStyle.bodyMd.copyWith(
                  color: AppColors.navyMuted,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
