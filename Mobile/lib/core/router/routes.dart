import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../core/error/error_copy.dart';
import '../../features/auth/presentation/view/create_account_view.dart';
import '../../features/auth/presentation/view/forgot_password_view.dart';
import '../../features/auth/presentation/view/onboarding_view.dart';
import '../../features/auth/presentation/view/reset_password_view.dart';
import '../../features/auth/presentation/view/sign_in_view.dart';
import '../../features/auth/presentation/view/splash_view.dart';
import '../../features/auth/presentation/view/verify_reset_otp_view.dart';
import '../../features/check_in/domain/entities/check_in_entity.dart';
import '../../features/check_in/presentation/view/home_view.dart';
import '../../features/check_in/presentation/view/weekly_check_in_view.dart';
import '../../features/history/presentation/view/history_empty_view.dart';
import '../../features/history/presentation/view/history_view.dart';
import '../../features/prediction/domain/entities/prediction_entity.dart';
import '../../features/prediction/presentation/view/calculating_view.dart';
import '../../features/prediction/presentation/view/error_view.dart';
import '../../features/prediction/presentation/view/result_view.dart';
import '../../features/profile/presentation/view/profile_view.dart';
import '../../features/profile/presentation/view/work_profile_view.dart';
import '../widgets/app_bottom_nav_bar.dart';

/// Route paths and names for all screens in Steady.
class AppRoutes {
  AppRoutes._();

  // Paths
  static const String splash = '/';
  static const String onboarding = '/onboarding';
  static const String signIn = '/sign-in';
  static const String createAccount = '/create-account';
  static const String forgotPassword = '/forgot-password';
  static const String verifyResetOtp = '/verify-reset-otp';
  static const String resetPassword = '/reset-password';
  static const String workProfile = '/work-profile';
  static const String home = '/home';
  static const String weeklyCheckIn = '/check-in';
  static const String calculating = '/calculating';
  static const String result = '/result';
  static const String history = '/history';
  static const String historyEmpty = '/history-empty';
  static const String profile = '/profile';
  static const String error = '/error';

  // Route names
  static const String splashName = 'splash';
  static const String onboardingName = 'onboarding';
  static const String signInName = 'signIn';
  static const String createAccountName = 'createAccount';
  static const String forgotPasswordName = 'forgotPassword';
  static const String verifyResetOtpName = 'verifyResetOtp';
  static const String resetPasswordName = 'resetPassword';
  static const String workProfileName = 'workProfile';
  static const String homeName = 'home';
  static const String weeklyCheckInName = 'weeklyCheckIn';
  static const String calculatingName = 'calculating';
  static const String resultName = 'result';
  static const String historyName = 'history';
  static const String historyEmptyName = 'historyEmpty';
  static const String profileName = 'profile';
  static const String errorName = 'error';
}

class AppRouter {
  AppRouter._();

  static final GlobalKey<NavigatorState> _rootNavigatorKey =
      GlobalKey<NavigatorState>(debugLabel: 'root');

  static final GoRouter router = GoRouter(
    navigatorKey: _rootNavigatorKey,
    initialLocation: AppRoutes.splash,
    routes: [
      GoRoute(
        path: AppRoutes.splash,
        name: AppRoutes.splashName,
        builder: (context, state) => const SplashView(),
      ),
      GoRoute(
        path: AppRoutes.onboarding,
        name: AppRoutes.onboardingName,
        builder: (context, state) => const OnboardingView(),
      ),
      GoRoute(
        path: AppRoutes.signIn,
        name: AppRoutes.signInName,
        builder: (context, state) {
          final initialEmail = state.extra is String
              ? state.extra as String
              : state.uri.queryParameters['email'];
          return SignInView(initialEmail: initialEmail);
        },
      ),
      GoRoute(
        path: AppRoutes.createAccount,
        name: AppRoutes.createAccountName,
        builder: (context, state) => const CreateAccountView(),
      ),
      GoRoute(
        path: AppRoutes.forgotPassword,
        name: AppRoutes.forgotPasswordName,
        builder: (context, state) => const ForgotPasswordView(),
      ),
      GoRoute(
        path: AppRoutes.verifyResetOtp,
        name: AppRoutes.verifyResetOtpName,
        builder: (context, state) => const VerifyResetOtpView(),
      ),
      GoRoute(
        path: AppRoutes.resetPassword,
        name: AppRoutes.resetPasswordName,
        builder: (context, state) => const ResetPasswordView(),
      ),
      GoRoute(
        path: AppRoutes.workProfile,
        name: AppRoutes.workProfileName,
        builder: (context, state) => const WorkProfileView(),
      ),
      StatefulShellRoute.indexedStack(
        builder: (context, state, navigationShell) {
          return Scaffold(
            body: navigationShell,
            bottomNavigationBar: AppBottomNavBar(
              currentIndex: navigationShell.currentIndex,
              onTap: (index) => navigationShell.goBranch(
                index,
                initialLocation: index == navigationShell.currentIndex,
              ),
            ),
          );
        },
        branches: [
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.home,
                name: AppRoutes.homeName,
                builder: (context, state) => const HomeView(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.weeklyCheckIn,
                name: AppRoutes.weeklyCheckInName,
                builder: (context, state) => const WeeklyCheckInView(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.history,
                name: AppRoutes.historyName,
                builder: (context, state) => const HistoryView(),
              ),
            ],
          ),
          StatefulShellBranch(
            routes: [
              GoRoute(
                path: AppRoutes.profile,
                name: AppRoutes.profileName,
                builder: (context, state) => const ProfileView(),
              ),
            ],
          ),
        ],
      ),
      GoRoute(
        path: AppRoutes.calculating,
        name: AppRoutes.calculatingName,
        builder: (context, state) {
          final checkIn = state.extra is CheckInEntity
              ? state.extra as CheckInEntity
              : null;
          return CalculatingView(checkIn: checkIn);
        },
      ),
      GoRoute(
        path: AppRoutes.result,
        name: AppRoutes.resultName,
        builder: (context, state) {
          final prediction = state.extra is PredictionEntity
              ? state.extra as PredictionEntity
              : null;
          final fromHistory = state.uri.queryParameters['from'] == 'history';
          return ResultView(
            prediction: prediction,
            returnToPrevious: fromHistory,
          );
        },
      ),
      GoRoute(
        path: AppRoutes.historyEmpty,
        name: AppRoutes.historyEmptyName,
        builder: (context, state) => const HistoryEmptyView(),
      ),
      GoRoute(
        path: AppRoutes.error,
        name: AppRoutes.errorName,
        builder: (context, state) {
          final extra = state.extra;
          if (extra is ErrorRouteArgs) {
            return ErrorView(
              errorType: extra.errorType,
              source: extra.source,
              mayHaveBeenReceived: extra.mayHaveBeenReceived,
              submitStartedAtUtc: extra.submitStartedAtUtc,
            );
          }
          if (extra is AppErrorType) {
            return ErrorView(errorType: extra);
          }
          return const ErrorView();
        },
      ),
    ],
  );
}
