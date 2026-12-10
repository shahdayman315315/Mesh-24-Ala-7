import 'package:flutter/material.dart';
import 'package:flutter_bloc/flutter_bloc.dart';
import 'package:flutter_screenutil/flutter_screenutil.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/config/app_config.dart';
import '../../../../core/router/routes.dart';
import '../../../../core/theme/app_colors.dart';
import '../../../../core/theme/app_spacing.dart';
import '../../../../core/theme/app_text_style.dart';
import '../../../../core/widgets/app_button.dart';
import '../cubit/auth_cubit.dart';
import '../widgets/onboarding_graphic.dart';
import '../widgets/onboarding_page_dots.dart';

class _OnboardingSlideData {
  const _OnboardingSlideData({
    required this.type,
    required this.title,
    required this.subtitle,
  });

  final OnboardingGraphicType type;
  final String title;
  final String subtitle;
}

/// Swipeable onboarding section with Skip, page indicators, and Continue action.
class OnboardingContentSection extends StatefulWidget {
  const OnboardingContentSection({super.key});

  @override
  State<OnboardingContentSection> createState() =>
      _OnboardingContentSectionState();
}

class _OnboardingContentSectionState extends State<OnboardingContentSection> {
  late final PageController _pageController;
  int _currentPage = 0;

  static final List<_OnboardingSlideData> _slides = [
    const _OnboardingSlideData(
      type: OnboardingGraphicType.gauge,
      title: 'See how your\nworkload adds up',
      subtitle:
          'Answer one quick question each week and\nget an estimate of your burn rate.',
    ),
    const _OnboardingSlideData(
      type: OnboardingGraphicType.factors,
      title: 'Understand what\ndrives the score',
      subtitle:
          'See which weekly factors contributed most\nto your model estimate, not a diagnosis.',
    ),
    const _OnboardingSlideData(
      type: OnboardingGraphicType.privacy,
      title: 'Private by design,\nbuilt for reflection',
      subtitle:
          'Your check-ins stay yours inside ${AppConfig.appName},\nso you can spot patterns early.',
    ),
  ];

  @override
  void initState() {
    super.initState();
    _pageController = PageController();
  }

  @override
  void dispose() {
    _pageController.dispose();
    super.dispose();
  }

  void _finishOnboarding() {
    context.read<AuthCubit>().markOnboardingSeen();
    context.goNamed(AppRoutes.signInName);
  }

  void _onContinuePressed() {
    if (_currentPage < _slides.length - 1) {
      _pageController.nextPage(
        duration: const Duration(milliseconds: 240),
        curve: Curves.easeOut,
      );
    } else {
      _finishOnboarding();
    }
  }

  @override
  Widget build(BuildContext context) {
    final isLastPage = _currentPage == _slides.length - 1;

    return SafeArea(
      child: Padding(
        padding: EdgeInsets.symmetric(horizontal: AppSpacing.pageMargin.w),
        child: Column(
          children: [
            SizedBox(height: AppSpacing.gutterMd.h),
            Align(
              alignment: Alignment.centerRight,
              child: TextButton(
                onPressed: _finishOnboarding,
                child: Text(
                  'Skip',
                  style: AppTextStyle.labelMd.copyWith(
                    color: AppColors.onSurfaceVariant,
                  ),
                ),
              ),
            ),
            Expanded(
              child: PageView.builder(
                controller: _pageController,
                itemCount: _slides.length,
                onPageChanged: (index) => setState(() => _currentPage = index),
                itemBuilder: (context, index) {
                  final slide = _slides[index];
                  return Column(
                    mainAxisAlignment: MainAxisAlignment.center,
                    children: [
                      OnboardingGraphic(type: slide.type),
                      SizedBox(height: AppSpacing.section.h),
                      Text(
                        slide.title,
                        textAlign: TextAlign.center,
                        style: AppTextStyle.headlineLg,
                      ),
                      SizedBox(height: AppSpacing.gutterMd.h),
                      Text(
                        slide.subtitle,
                        textAlign: TextAlign.center,
                        style: AppTextStyle.bodyMd,
                      ),
                    ],
                  );
                },
              ),
            ),
            OnboardingPageDots(
              count: _slides.length,
              currentIndex: _currentPage,
            ),
            SizedBox(height: AppSpacing.gutterXl.h),
            AppButton(
              label: isLastPage ? 'Get started' : 'Continue',
              onPressed: _onContinuePressed,
            ),
            SizedBox(height: AppSpacing.gutterLg.h),
          ],
        ),
      ),
    );
  }
}
