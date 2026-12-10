# Progress — Step 2: Auth Screens

- [x] **AppConfig & Splash State**: Added `AppConfig.appName = 'mesh 24/7'`, updated `main.dart` & `APP_SPEC.md`, and added `resolveSplash()` / `markOnboardingSeen()` in `AuthCubit` (`lib/core/config/app_config.dart`, `lib/features/auth/presentation/cubit/auth_cubit.dart`, `auth_state.dart`).
- [x] **Splash Screen**: Built `BrandLogoBadge`, `SplashDecorations`, `SplashContentSection`, and `SplashView` (`lib/features/auth/presentation/widgets/brand_logo_badge.dart`, `splash_decorations.dart`, `sections/splash_content_section.dart`, `view/splash_view.dart`).
- [x] **Onboarding Screen**: Built `OnboardingGraphic`, `OnboardingPageDots`, `OnboardingContentSection`, and `OnboardingView` (`lib/features/auth/presentation/widgets/onboarding_graphic.dart`, `onboarding_page_dots.dart`, `sections/onboarding_content_section.dart`, `view/onboarding_view.dart`).
- [x] **Validators & Sign in Screen**: Built `AppValidators`, `AuthHeaderDecoration`, `SignInFormSection`, and `SignInView` (`lib/core/utils/app_validators.dart`, `lib/features/auth/presentation/widgets/auth_header_decoration.dart`, `sections/sign_in_form_section.dart`, `view/sign_in_view.dart`).
- [x] **Create account Screen**: Built `TermsAgreementRow`, `CreateAccountFormSection`, and `CreateAccountView` (`lib/features/auth/presentation/widgets/terms_agreement_row.dart`, `sections/create_account_form_section.dart`, `view/create_account_view.dart`).
- [x] **Forgot password Screen**: Built `ForgotPasswordFormSection` and `ForgotPasswordView` (`lib/features/auth/presentation/sections/forgot_password_form_section.dart`, `view/forgot_password_view.dart`).
- [ ] **Final Verification**: Run `flutter analyze` and confirm all auth flows.

# Progress — Step 3: Core Flow (Work Profile, Home, Weekly Check-in, Calculating)

- [x] **Config & Validators**: Added `workHoursMin`/`workHoursMax` and default input constants in `AppConfig` (`lib/core/config/app_config.dart`), and added `jobLevel`/`workHours` validators in `AppValidators` (`lib/core/utils/app_validators.dart`).
- [x] **Work Profile Screen**: Built `PillToggleSelector`, `WorkHoursStepper`, `WfhSetupCard`, `WorkProfileFormSection`, and `WorkProfileView` (`lib/features/profile/presentation/widgets/`, `sections/work_profile_form_section.dart`, `view/work_profile_view.dart`).
- [x] **Mock Demo User**: Seeded in-memory demo user in `AuthMockData` (`sara@company.com` / `Password123`, `hasCompletedWorkProfile: true`, with default profile and 1 previous prediction `0.68`). New accounts created via Create account start with no work profile and no predictions.
- [x] **Home Screen**: Built `DateFormatter`, `HomeHeader`, `BurnRateSummaryCard`, `FirstCheckInPromptCard`, `HomeStatCard`, `HomeCheckInCard`, `HomeDashboardSection`, and `HomeView` (`lib/core/utils/date_formatter.dart`, `lib/features/check_in/presentation/widgets/`, `sections/home_dashboard_section.dart`, `view/home_view.dart`).
- [x] **Weekly Check-in Screen & Rolling 7-Day Availability**:
  - Replaced weekday window (`checkInOpenWeekdays`) with rolling 7-day interval (`AppConfig.checkInIntervalDays = 7`) from `lastSubmittedAt` in `GetCheckInAvailabilityUseCase` and `CheckInAvailabilityEntity` (`isOpen`, `nextOpenDate`, `hasSubmittedRecently`).
  - Added temporary debug override `AppConfig.debugForceCheckInState` (`DebugCheckInState`: `open`, `locked`, `alreadySubmitted`; default `null`).
  - Updated `DateFormatter` (`monthDay`) to remove weekday names/numbers, and updated `HomeDashboardSection`, `FirstCheckInPromptCard`, and `HomeCheckInCard` so new accounts never see a "Next check-in" date before their first submission.
  - Updated `CheckInMockData` & `CheckInMockDataSource` (`demo` user `lastSubmittedAt` = 3 days ago; new accounts have no `lastSubmittedAt`).
  - Built `CheckInInfoNote`, `CheckInStatusState`, `WeeklyCheckInSection`, and `WeeklyCheckInView` (`lib/features/check_in/presentation/widgets/`, `sections/weekly_check_in_section.dart`, `view/weekly_check_in_view.dart`).
  - Fixed `AppNumberChips` (`lib/core/widgets/app_number_chips.dart`) to render aligned equal-column rows using `AppConfig.numberChipsPerRow = 5` (2 rows of 5 for 1–10).
  - Made `chipsPerRow` optional (default `null`) in `AppNumberChips` and renamed `AppConfig.resourceAllocationChipsPerRow = 5` so Work Profile Job level stays single-row while Weekly Check-in Resource Allocation uses 2 aligned rows of 5.
- [x] **Calculating Screen**: Built `CalculatingProgressRing`, `CalculatingStepItem`, `CalculatingStatusSection`, and `CalculatingView`; wired check-in submission values + work profile into `PredictionCubit`, added `AppConfig.calculatingStepDuration`, blocked back navigation while calculating, added lifecycle-safe animation/prediction completion navigation to Result (`pushReplacementNamed`) and Error (`Try again` returns to Weekly check-in).
  - Created: `lib/features/prediction/presentation/widgets/calculating_progress_ring.dart`, `lib/features/prediction/presentation/widgets/calculating_step_item.dart`, `lib/features/prediction/presentation/sections/calculating_status_section.dart`
  - Changed: `lib/core/config/app_config.dart`, `lib/core/router/routes.dart`, `lib/features/check_in/presentation/sections/weekly_check_in_section.dart`, `lib/features/prediction/data/datasources/prediction_remote_datasource.dart`, `lib/features/prediction/data/datasources/prediction_mock_datasource.dart`, `lib/features/prediction/data/datasources/prediction_real_datasource.dart`, `lib/features/prediction/data/repositories/prediction_repository_impl.dart`, `lib/features/prediction/domain/repositories/prediction_repository.dart`, `lib/features/prediction/domain/usecases/prediction_usecases.dart`, `lib/features/prediction/presentation/cubit/prediction_cubit.dart`, `lib/features/prediction/presentation/view/calculating_view.dart`, `lib/features/prediction/presentation/view/error_view.dart`

# Progress — Step 6: Result Screen

- [x] **Result Screen**: Built `ResultScoreHeader`, `ShapFactorRow`, `CheckInInputsSummary`, `PredictionDisclaimerCard`, `ResultContentSection`, and `ResultView` following `screens/result and explaination.png` and `steady_design_system.md` (omitting Gender per design system guardrails).
  - Centralized all level messages, non-causal SHAP wording ("contributes to", "pushes up", "pulls down"), and disclaimer copy in `PredictionCopy`.
  - Extended `PredictionEntity` / `PredictionModel` with optional `mentalFatigue` and `resourceAllocation` so submitted inputs appear both when navigating from Calculating and when opening the latest saved prediction from Home ("View result").
  - Updated `PredictionMockDataSource.calculatePrediction` to compute dynamic SHAP contributions consistent with the inputs (top factors: Mental Fatigue and Resource Allocation), compute `deltaFromLastWeek` against the previous prediction (or `null` when none exists), and persist the latest prediction in memory so Home updates automatically.
  - Configured `PopScope` and the app bar back button to always return to Home, with shimmer only during real loading and safe empty/error states when data is missing.
  - Created: `lib/features/prediction/domain/constants/prediction_copy.dart`, `lib/features/prediction/presentation/widgets/result_score_header.dart`, `lib/features/prediction/presentation/widgets/shap_factor_row.dart`, `lib/features/prediction/presentation/widgets/check_in_inputs_summary.dart`, `lib/features/prediction/presentation/widgets/prediction_disclaimer_card.dart`, `lib/features/prediction/presentation/sections/result_content_section.dart`
  - Changed: `lib/core/router/routes.dart`, `lib/core/utils/date_formatter.dart`, `lib/features/prediction/domain/entities/prediction_entity.dart`, `lib/features/prediction/data/models/prediction_model.dart`, `lib/features/prediction/data/mock/prediction_mock_data.dart`, `lib/features/prediction/data/datasources/prediction_mock_datasource.dart`, `lib/features/prediction/presentation/sections/calculating_status_section.dart`, `lib/features/prediction/presentation/view/result_view.dart`

# Progress — Step 7: History Screen (with Empty State)

- [x] **History Screen & Empty State**: Built `HistoryHeader`, `HistoryTrendChart`, `HistoryListItem`, `HistoryShimmer`, `HistoryContentSection`, and updated `HistoryView` and `HistoryEmptyView` following `screens/history.png`, `screens/empty state.png`, and `steady_design_system.md`.
  - Added `DateFormatter.historyDate` (sentence-case `'Today'`, `'Yesterday'`, or `monthDay`, with no hardcoded weekday names).
  - Synced in-memory predictions between `PredictionMockData`, `PredictionMockDataSource`, and `HistoryMockDataSource` so the seeded demo user starts with its 1 previous prediction (`0.68`), new accounts start empty, and newly calculated predictions appear at the top of History immediately.
  - Extended `HistoryItemEntity` / `HistoryItemModel` with an optional `PredictionEntity? prediction` and `HistoryItemModel.fromPrediction` so tapping any history row opens `ResultView` for that exact prediction, with back navigation returning to History (`returnToPrevious` via `from=history` query parameter).
  - Handled shimmer loading, empty state (`Start check-in` button navigating to Weekly check-in without mentioning weekdays or next check-in dates), error retry state, and missing-field fallbacks safely.
  - Created: `lib/features/history/presentation/widgets/history_header.dart`, `lib/features/history/presentation/widgets/history_trend_chart.dart`, `lib/features/history/presentation/widgets/history_list_item.dart`, `lib/features/history/presentation/widgets/history_shimmer.dart`, `lib/features/history/presentation/sections/history_content_section.dart`
  - Changed: `lib/core/utils/date_formatter.dart`, `lib/core/router/routes.dart`, `lib/features/prediction/data/mock/prediction_mock_data.dart`, `lib/features/prediction/data/datasources/prediction_mock_datasource.dart`, `lib/features/prediction/presentation/view/result_view.dart`, `lib/features/history/domain/entities/history_item_entity.dart`, `lib/features/history/data/models/history_item_model.dart`, `lib/features/history/data/datasources/history_mock_datasource.dart`, `lib/features/history/presentation/view/history_view.dart`, `lib/features/history/presentation/view/history_empty_view.dart`

# Progress — Step 8: Profile Screen

- [x] **Profile Screen**: Built `ProfileHeader`, `WorkProfileSummaryCard`, `WorkProfileEditor`, `ProfilePrivacyCard`, `ProfileShimmer`, `ProfileContentSection`, and updated `ProfileView` following `screens/profile.png` and `steady_design_system.md` (omitting `Download my data` / `Delete my data` per Step 8 scope).
  - Centralized all Profile screen copy (including the future-estimates note, privacy note, confirmation toast, and sign-out dialog copy) in `ProfileCopy`.
  - Reused existing work profile widgets (`PillToggleSelector`, `AppNumberChips`, `WorkHoursStepper`, `WfhSetupCard`) for editing, validated with `AppValidators` and `AppConfig` bounds, and kept Save disabled until changes are made and valid.
  - Added sign-out confirmation dialog clearing the in-memory session via `AuthCubit.signOut()`, resetting `ProfileCubit`, and navigating to Sign in.
  - Created: `lib/features/profile/domain/constants/profile_copy.dart`, `lib/features/profile/presentation/widgets/profile_header.dart`, `lib/features/profile/presentation/widgets/work_profile_summary_card.dart`, `lib/features/profile/presentation/widgets/work_profile_editor.dart`, `lib/features/profile/presentation/widgets/profile_privacy_card.dart`, `lib/features/profile/presentation/widgets/profile_shimmer.dart`, `lib/features/profile/presentation/sections/profile_content_section.dart`
  - Changed: `lib/features/profile/presentation/cubit/profile_cubit.dart`, `lib/features/profile/presentation/view/profile_view.dart`
- [x] **Home Avatar -> Profile Tab**: Made the avatar in `HomeHeader` tappable via `onAvatarTap` in `HomeDashboardSection` to switch to the `AppRoutes.profileName` bottom-nav tab (`lib/features/check_in/presentation/widgets/home_header.dart`, `lib/features/check_in/presentation/sections/home_dashboard_section.dart`).

# Progress — Step 9: Error Screen & Error Handling

- [x] **Error Screen (`ErrorView`)**: Completed `ErrorView` (`View -> Section -> Widget`) with `ErrorContentSection` and `ErrorStateWidget` matching `screens/error state.png` and `steady_design_system.md`.
  - Centralized all user-facing error copy in `ErrorCopy` (`lib/core/error/error_copy.dart`) with `AppErrorType` (`connection`, `generic`, defaulting to `generic`) and `AppErrorSource` (`prediction`, `history`, `profile`), ensuring raw exception messages and stack traces are never displayed.
  - Wired `"Try again"` to return to Weekly check-in for failed predictions and reload the originating screen for History/Profile, `"Back to home"` to navigate to Home, and `PopScope` + AppBar back button so back navigation never leaves the user on a broken screen.
  - Hardened failure paths in Calculating, Result, History, Profile load, and Profile save so every failure shows `ErrorView` or a safe inline error state with retry (no white screens).
  - Added temporary `AppConfig.debugForcePredictionError` (`bool`, default `false`, `REMOVE BEFORE DELIVERY`) so `PredictionMockDataSource.calculatePrediction` throws `NetworkFailure` when enabled.
  - Created: `lib/core/error/error_copy.dart`, `lib/features/prediction/presentation/widgets/error_state_widget.dart`, `lib/features/prediction/presentation/sections/error_content_section.dart`
  - Changed: `lib/core/config/app_config.dart`, `lib/core/router/routes.dart`, `lib/features/prediction/data/datasources/prediction_mock_datasource.dart`, `lib/features/prediction/presentation/cubit/prediction_state.dart`, `lib/features/prediction/presentation/cubit/prediction_cubit.dart`, `lib/features/prediction/presentation/sections/calculating_status_section.dart`, `lib/features/prediction/presentation/sections/result_content_section.dart`, `lib/features/prediction/presentation/view/error_view.dart`, `lib/features/history/presentation/cubit/history_state.dart`, `lib/features/history/presentation/cubit/history_cubit.dart`, `lib/features/history/presentation/sections/history_content_section.dart`, `lib/features/profile/domain/constants/profile_copy.dart`, `lib/features/profile/presentation/cubit/profile_state.dart`, `lib/features/profile/presentation/cubit/profile_cubit.dart`, `lib/features/profile/presentation/sections/profile_content_section.dart`, `lib/features/profile/presentation/sections/work_profile_form_section.dart`

- [x] **Bug Fix — Failed Prediction Must Not Lock Check-in**:
  - Updated `CheckInMockData` & `CheckInMockDataSource` so `submitCheckIn` no longer persists `lastSubmittedAt` before prediction succeeds; `PredictionMockDataSource.calculatePrediction` now records both the prediction and `lastSubmittedAt` together only on success, and `CalculatingStatusSection` refreshes `CheckInCubit.loadAvailability()` when `PredictionSuccess` is emitted.
  - Updated `GetCheckInAvailabilityUseCase` (wired via `injection_container.dart`) with a defensive rule: if the user has no saved prediction, `isOpen` is always `true` even if `lastSubmittedAt` exists.
  - Updated `HomeDashboardSection` so `HomeCheckInCard` is only shown when a saved prediction exists; when `prediction == null`, Home shows `FirstCheckInPromptCard`.
  - **Real datasource / backend contract**: Submitting a check-in and creating the prediction must be one atomic operation on the backend (or the backend must roll back the check-in `lastSubmittedAt` if prediction creation fails) so a failed prediction never locks the user out of their weekly check-in.
  - Changed: `lib/features/check_in/data/mock/check_in_mock_data.dart`, `lib/features/check_in/data/datasources/check_in_mock_datasource.dart`, `lib/features/prediction/data/datasources/prediction_mock_datasource.dart`, `lib/features/check_in/domain/usecases/get_check_in_availability_usecase.dart`, `lib/core/di/injection_container.dart`, `lib/features/prediction/presentation/sections/calculating_status_section.dart`, `lib/features/check_in/presentation/sections/home_dashboard_section.dart`

- [x] **Bug Fix — Home Dashboard State After Failed Prediction**: Scoped a dedicated `PredictionCubit` to `HomeView` and added route-return refresh in `HomeDashboardSection` so calculation failures never put Home into an error state (`lib/features/check_in/presentation/view/home_view.dart`, `lib/features/check_in/presentation/sections/home_dashboard_section.dart`).

## Open items
- Confirm ranges (Job level, Mental Fatigue, Resource Allocation) in `AppConfig`.
- Confirm Low/Moderate/High burn rate thresholds (`burnRateLowThreshold`, `burnRateHighThreshold`) in `AppConfig`.
- Finalize API contract with the backend teammate (including atomic check-in submit + prediction).
- Retrain model with Gender.
- Weekly reminder notification when the check-in opens (local notifications or backend).

# Progress — Step 11: App Identity

- [x] **Native App Identity Updated**:
  - **Identifier**: `com.mesh247.app` (`com.mesh247.app.RunnerTests` for iOS `RunnerTests`)
  - **Display name**: `mesh 24/7`
  - **Dart package name note**: The Dart `name:` in `pubspec.yaml` (`mesh24`) was intentionally NOT changed so existing `package:` imports remain intact; Dart code continues to use `AppConfig.appName`.
  - **Files changed**:
    - Android: `android/app/build.gradle.kts` (`namespace`, `applicationId`), `android/app/src/main/AndroidManifest.xml` (`android:label`), moved `MainActivity.kt` to `android/app/src/main/kotlin/com/mesh247/app/MainActivity.kt` and removed old `com/example/mesh24` folder.
    - iOS: `ios/Runner.xcodeproj/project.pbxproj` (`PRODUCT_BUNDLE_IDENTIFIER`), `ios/Runner/Info.plist` (`CFBundleDisplayName`, `CFBundleName`).
    - Web / Desktop display titles: `web/index.html`, `web/manifest.json`, `windows/runner/main.cpp`, `windows/runner/Runner.rc`, `linux/runner/my_application.cc`.

# Progress — Step 10: Cleanup Before Delivery

- [x] **All Screens Complete**: All 14 screens (Splash, Onboarding, Sign in, Create account, Forgot password, Work profile, Home, Weekly check-in, Calculating, Result and explanation, History, History empty, Profile, Error) are implemented and wired.
- [x] **Removed Temporary Debug Flags**:
  - Removed `DebugCheckInState`, `AppConfig.debugForceCheckInState`, and `AppConfig.debugForcePredictionError` from `lib/core/config/app_config.dart`.
  - Removed forced-state branch in `GetCheckInAvailabilityUseCase` (`lib/features/check_in/domain/usecases/get_check_in_availability_usecase.dart`), keeping the real rolling 7-day logic, first check-in always open, and failed-prediction-does-not-count-as-check-in rules intact.
  - Removed `debugForcePredictionError` check and unused `failures.dart` import from `PredictionMockDataSource` (`lib/features/prediction/data/datasources/prediction_mock_datasource.dart`).
  - Updated comments in `CheckInStatusState` and `HomeCheckInCard`.
  - **Unused UI state note**: The `"locked"` UI state in `CheckInStatusState` (`lib/features/check_in/presentation/widgets/check_in_status_state.dart`) and `HomeCheckInCard` (`lib/features/check_in/presentation/widgets/home_check_in_card.dart`) is kept intact so nothing breaks, and is currently unused by the real availability logic.
- [x] **Hardcoded Values Audit**:
  - Replaced hardcoded `7 days` in `CheckInStatusState` with `${AppConfig.checkInIntervalDays}`.
  - Verified no hardcoded weekday names exist in `lib/` and `"mesh 24/7"` appears only in `AppConfig.appName`.
  - Remaining non-trivial/intentional constants left in place: `AppValidators.minPasswordLength` (`8`) and full-name minimum length (`2`) in `lib/core/utils/app_validators.dart`, plus mock formula weights and seed offsets in `lib/features/*/data/mock/` and `PredictionMockDataSource`.
- [x] **Updated `APP_SPEC.md`**: Updated navigation (4 tabs), rolling 7-day check-in rule (removing Thursday–Saturday / weekday windows), check-in states (noting unused `locked` state), atomic submit + prediction requirement, planned weekly reminder notification, and Error screen cases.

# Progress — Step 12a: Branding Assets Generator

- [x] **Created Branding Generator**: Added `tool/generate_branding_test.dart` to render the existing Splash logo mark (`BrandLogoBadge`: `AppColors.accent` rounded square with `AppColors.primary` gauge arc and needle) via `CustomPainter` / `Canvas` at high resolution without text or `google_fonts`:
  - `assets/branding/app_icon.png` (`1024x1024`, opaque `AppColors.primary` background, mark sized at `55%` inside the central `66%` Android adaptive-icon safe zone).
  - `assets/branding/splash_logo.png` (`512x512`, transparent background, mark only).
- [ ] **Run Generator**: Run the following command to generate the PNG files:
  ```
  flutter test tool/generate_branding_test.dart
  ```
- **Note**: You can replace `assets/branding/app_icon.png` (and/or `assets/branding/splash_logo.png`) later with a custom-designed logo and rerun the icon/splash generation commands from Step 12.

# Progress — Step 12: App Icon & Native Splash (Blocked)

- [ ] **Blocked — Missing `assets/branding/app_icon.png`**: Checked `assets/branding/` before modifying `pubspec.yaml`, and `assets/branding/app_icon.png` (and `assets/branding/splash_logo.png`) does not exist yet. Stopped without creating any images or editing `pubspec.yaml`.
  - Run `flutter test tool/generate_branding_test.dart` (from Step 12a) or place your `1024x1024` `assets/branding/app_icon.png` file in place, then re-run Step 12.

# Progress — Step 11a: Real Auth API

- [x] **Base URL & Config Switch**: Set `AppConfig.baseUrl` to `http://mesh24ala7.runasp.net` and added `AppConfig.useRealAuth = true` (keeps `AppConfig.useMockData = true` for all other features; forgot/reset password still mock (backend 500)).
- [x] **Secure Token Storage & JWT Parsing**: Added `flutter_secure_storage`, created `TokenStorage` (`lib/core/storage/token_storage.dart`) registered in `get_it`, and `JwtPayloadParser` (`lib/core/utils/jwt_payload_parser.dart`) to parse `name` and `email` claims with graceful fallback.
- [x] **ProblemDetails Mapper**: Added `ApiException` (`lib/core/error/api_exception.dart`), `ValidationFailure.fieldErrors` (`lib/core/error/failures.dart`), and updated `ErrorHandler` (`lib/core/error/error_handler.dart`) for 400 field errors, 401, 423, network/timeout, and generic 5xx messages.
- [x] **Dio Auth Interceptor**: Added `AuthInterceptor` (`lib/core/api/auth_interceptor.dart`) wired into `DioConsumer` (`lib/core/api/dio_consumer.dart`) to attach `Authorization: Bearer <accessToken>` (except register/login/refresh), refresh once on 401 with a `Completer` lock, rotate tokens, retry original requests, and clear tokens + redirect to Sign in on refresh failure.
- [x] **Auth Endpoints & Flow**:
  - `POST /api/auth/register` -> auto-calls `POST /api/auth/login` -> routes new users to Work profile.
  - `POST /api/auth/login` -> stores tokens and decodes JWT user claims.
  - `POST /api/auth/refresh` -> rotates refresh token on Splash session restore or 401.
  - `POST /api/auth/logout` -> always clears local tokens and navigates to Sign in even if the request fails.
  - **Note**: forgot/reset password still mock (backend 500).
- [x] **Android Cleartext & Permissions**: Added `INTERNET` permission and `android:usesCleartextTraffic="true"` (with TODO to remove when backend moves to HTTPS) in `android/app/src/main/AndroidManifest.xml`.
- [x] **Sign in / Create account Field Errors & Splash**: Updated `AuthCubit`, `AuthState`, `SignInFormSection`, and `CreateAccountFormSection` to map server field errors to matching `AppTextField`s and restore valid sessions on Splash.
- [x] **Register 409 Conflict (`Step 11a-fix`)**: register 409 = email already registered (`EmailAlreadyRegisteredFailure`, `traceId` logged in debug only, inline email error + `"Sign in instead"` prefilling Sign in).
- [x] **Password Rules & Multi-Message 400 (`Step 11a-fix2` / `Step 11a-fix3`)**: Confirmed password rules in `AppConfig` (min length 6, at least one uppercase, one lowercase, one digit, one non-alphanumeric character), live `PasswordRulesChecklist` widget (length, uppercase, lowercase, number, special character; reusable for future Reset password screen), disabled submit until rules + confirm match, and multi-message case-insensitive 400 field error mapping with `detail` snackbar fallback.

# Progress — Step 11b: Real Work Profile & Profile APIs

- [x] **Config & Ranges TODO**: Added `AppConfig.useRealProfile = true` (dashboard/check-in/prediction/history still mock with `AppConfig.useMockData = true`), and added `TODO: unconfirmed with the team; backend accepts 0 for both, so validate on the client` on `jobLevelMin`/`jobLevelMax` and `workHoursMin`/`workHoursMax`.
- [x] **Entities, DTOs & Datasource**:
  - Added `UserProfileEntity` (`lib/features/profile/domain/entities/user_profile_entity.dart`), `WorkProfileRequestDto` & `UserProfileModel` (`lib/features/profile/data/models/profile_dtos.dart`), and updated `WorkProfileEntity` / `WorkProfileModel` to map `designation` <-> `jobLevel` and `workHoursPerDay` <-> `workHoursPerDay`, plus exact strings (`"Female"`/`"Male"`, `"Product"`/`"Service"`, `"Yes"`/`"No"`).
  - Wired `ProfileRealDataSource` (`lib/features/profile/data/datasources/profile_real_datasource.dart`) via the existing `DioConsumer` + `AuthInterceptor` to:
    - `GET /api/profile/me` (returns `null` on 404)
    - `POST /api/work-profile` (falls back to `PUT /api/work-profile/me` on 409)
    - `GET /api/work-profile/me` (returns `null` on 404)
    - `PUT /api/work-profile/me`
- [x] **Routing Rule (`hasCompletedWorkProfile`) & In-Memory Caching**:
  - Removed hardcoded `hasCompletedWorkProfile: true` from `AuthRealDataSource` and `AuthTokensDto.toUserModel`.
  - After sign in and on Splash session restore, `SignInFormSection` and `SplashContentSection` call `ProfileCubit.loadProfile(forceRefresh: true)` (`GET /api/profile/me`): if 404 or `workProfile == null` -> Work profile, otherwise -> Home. Register + auto-login routes new users to Work profile.
  - `ProfileCubit` caches `UserProfileEntity` in memory so Home and Profile do not refetch on tab switches, and refetches after login and after work profile mutations.
- [x] **Home Header, Work Profile & Profile Screens**:
  - `HomeDashboardSection` reads `fullName` from `ProfileCubit` (`/api/profile/me`) instead of the JWT.
  - `WorkProfileFormSection` saves via `POST /api/work-profile` (409 -> `PUT`), navigates to Home on success, and displays case-insensitive server 400 field errors under matching fields.
  - `ProfileContentSection` & `WorkProfileEditor` display `fullName`, `email`, and work profile fields from `/api/profile/me`, edit via `PUT /api/work-profile/me` with inline field errors, and refresh from `/api/profile/me`.
  - **Note**: Dashboard, check-in, prediction, and history are still mock (`AppConfig.useMockData = true`).
- [x] **Confirmed Ranges (`Step 11b-fix`)**:
  - `designation` (`jobLevelMin = 0`, `jobLevelMax = 5`) confirmed (`0..5` integer chips); removed TODO.
  - `workHoursPerDay` (`workHoursMin = 1`, `workHoursMax = 24`, `workHoursMaxDecimals = 2`, `defaultWorkHours = 7.0`) updated to `double` across entity/model/DTO and decimal `AppTextField` inputs in Work profile & Profile editor (with TODO that the team still needs to confirm the real product range).
  - Client `Low`/`Moderate`/`High` burn rate levels continue to be computed from `burnRateScore` using `AppConfig` thresholds (backend `riskLevel` not used).

# Progress — Step 12: Forgot Password via Email OTP (Real API)

- [x] **Real Email OTP Endpoints & Interceptor**:
  - Added `ForgotPasswordRequestDto`, `VerifyResetOtpRequestDto`, and `ResetPasswordRequestDto` in `lib/features/auth/data/models/auth_dtos.dart`.
  - Implemented `forgotPassword`, `verifyResetOtp`, and `resetPassword` in `AuthRealDataSource` (`POST /api/auth/forgot-password`, `POST /api/auth/verify-reset-otp`, `POST /api/auth/reset-password`).
  - Removed the `AuthMockDataSource` fallback from `AuthRepositoryImpl` and `injection_container.dart`.
  - Added all three paths to `_publicAuthPaths` and `_noRefreshOn401Paths` in `AuthInterceptor` (no Bearer token, no 401 refresh) and excluded `/api/auth/verify-reset-otp` and `/api/auth/reset-password` request bodies from `DioConsumer`'s debug logger so OTPs are never printed.
  - Added `429` rate-limit handling in `ErrorHandler` and `AppValidators.otp`.
- [x] **Screens & In-Memory State**:
  - Updated `ForgotPasswordFormSection` (`Send Code` button, generic flow, clears flow state on exit).
  - Created `OtpCodeInput`, `VerifyResetOtpSection`, and `VerifyResetOtpView` (6-digit numeric input, 5-minute `mm:ss` expiry countdown, 60-second `Resend Code` cooldown restarting both timers, loading-disabled buttons).
  - Created `ResetPasswordFormSection` and `ResetPasswordView` (reuses `PasswordRulesChecklist` hidden until typing, submit button not disabled, maps 400 field errors, shows `"Password reset successful"` and navigates to Sign in).
  - Kept `email` and `otp` strictly in `AuthCubit` memory (cleared on success and on leaving/cancelling the flow).
  - Wired `/verify-reset-otp` (`AppRoutes.verifyResetOtpName`) and `/reset-password` (`AppRoutes.resetPasswordName`) in `lib/core/router/routes.dart`.
  - Updated `APP_SPEC.md` and `PROGRESS.md`.

# Progress — Step 13: Real Weekly Check-in + Dashboard + Result

- [x] **Config & Models**:
  - Added `AppConfig.useRealCheckIn = true` in `lib/core/config/app_config.dart` (preserving mock fallback when disabled; History remains untouched).
  - Updated `CheckInEntity`/`CheckInModel`, `PredictionEntity`/`PredictionModel`, `ShapFactorEntity`/`ShapFactorModel`, and added `DashboardEntity`/`DashboardModel` with `checkInId`, `processingStatus`, `submittedAt`, `modelNote`, `direction`, `displayOrder`, and unrounded numeric values.
- [x] **Real Datasources & DI**:
  - Wired `CheckInRealDataSource` and `PredictionRealDataSource` to `POST /api/check-ins` and `GET /api/dashboard` via `DioConsumer` (Bearer handled by `AuthInterceptor`).
  - Updated `injection_container.dart` and `main.dart` (avoiding unauthenticated `/api/dashboard` call on Splash).
- [x] **Home, Weekly Check-in, Calculating & Result**:
  - Updated `GetCheckInAvailabilityUseCase` and `CheckInCubit` to compute 7-day availability strictly from `latestPrediction.submittedAtUtc` (open immediately when `latestPrediction == null`, unaffected by failed `latestCheckIn`).
  - Updated `HomeDashboardSection` to render `latestPrediction`, `burnRateScoreDifference` (with sign), and new-user empty state from `GET /api/dashboard`.
  - Updated `WeeklyCheckInSection` & `CalculatingStatusSection` so `POST /api/check-ins` runs while Calculating is shown, routing to Error if `processingStatus != "Completed"` or `prediction == null`.
  - Updated `ResultContentSection`, `PredictionDisclaimerCard`, and `CheckInInputsSummary` to display `displayName` ordered by `displayOrder` (excluding `Work Hours Per Day`), `modelNote`, and client-computed `Low`/`Moderate`/`High` levels.
  - Updated `APP_SPEC.md` and `PROGRESS.md`.

# Progress — Step 14: Real History & History Line Chart

- [x] **Config & DI**: Added `AppConfig.useRealHistory = true` in `lib/core/config/app_config.dart` and wired `HistoryRemoteDataSource` in `lib/core/di/injection_container.dart` so History uses `HistoryRealDataSource` independently of `AppConfig.useMockData` (preserving `HistoryMockDataSource` for debugging).
- [x] **Paginated History Domain & Data Layer**:
  - Updated `HistoryItemEntity` / `HistoryItemModel` (`processingStatus`, nullable `burnRate` / `level`, `topFactorDisplayName`, local `recordedAt`) and added `HistoryPageEntity` / `HistoryPageModel` for `GET /api/check-ins?page=1&pageSize=20&status=`.
  - Updated `HistoryRealDataSource`, `HistoryMockDataSource`, `HistoryRepository`, `HistoryRepositoryImpl`, and `GetHistoryUseCase` to return paginated `HistoryPageEntity` results.
- [x] **History Cubit & Content Section**:
  - Updated `HistoryCubit` and `HistoryState` for paginated list loading (`loadMore` on scroll until `totalCount` is reached), pull-to-refresh (`loadHistory`), and full-history chart backfill (fetching all `pageSize: 20` pages when `totalCount` exceeds page 1, filtering `processingStatus == "Completed"` and `burnRateScore != null`, sorted ascending by `submittedAtUtc`).
  - Updated `HistoryContentSection` so tapping a completed row or chart point opens `ResultView` (`GET /api/check-ins/{checkInId}` via `CheckInModel.fromApiJson` with loading shimmer and friendly error + Retry), while non-completed rows (`Failed`/`Pending`) do nothing on tap.
- [x] **History List Row & `fl_chart` Line Chart**:
  - Added `DateFormatter.historyDateTime` and updated `HistoryListItem` to display local date/time, `burnRateScore * 100` with 2 decimals (`%`), client-computed `BurnRateLevel`, and `topFactorDisplayName` for completed items, or a clear status badge without percentage for `Failed`/`Pending` items.
  - Added `fl_chart` to `pubspec.yaml` and rebuilt `HistoryTrendChart` using `LineChart` (0%–100% Y axis, local date X axis, real points only including single-point rendering, level-colored dots, and tap-to-open detail).
- [x] **Docs**: Updated `APP_SPEC.md` and `PROGRESS.md`.

# Progress — Step 15: Robust Check-in Submit (Slow Responses & Duplicate Prevention)

- [x] **120s Submit Timeout**: Added `AppConfig.checkInSubmitReceiveTimeout = Duration(seconds: 120)` in `lib/core/config/app_config.dart`, optional `receiveTimeout` parameter on `ApiConsumer.post` / `DioConsumer.post`, and passed it in `PredictionRealDataSource.calculatePrediction` for `POST /api/check-ins` only (all other requests keep `AppConfig.receiveTimeout`).
- [x] **Duplicate Submit Guard**: Guarded `PredictionCubit.calculatePrediction` with an in-flight flag (`isSubmittingCheckIn`) and `submitStartedAtUtc` tracking, prevented re-triggering on `CalculatingStatusSection`, and disabled the Weekly check-in submit button (`isLoading`) while a submit is in flight.
- [x] **Calculating Slow-Response Message**: Added a 15-second timer in `CalculatingStatusSection` to display `"This is taking longer than usual, please keep the app open."` under the steps without fake progress.
- [x] **Timeout / Interrupted-Connection Recovery**: On timeout or mid-flight connection loss (`mayHaveBeenReceived == true`), `ErrorContentSection` informs the user that their check-in may have been received and `"Try again"` calls `GET /api/dashboard` first: if `latestPrediction` (`submittedAtUtc`) is newer than the submit attempt, it refreshes availability and navigates to `ResultView`; otherwise it allows resubmitting on Weekly check-in. Immediate pre-request `"no internet"` errors stay unchanged.
- [x] **History Processing Badge**: Verified `HistoryListItem` already displays a non-error `"Processing"` badge (`AppColors.accentSoft` / `AppColors.primary`).

# Progress — Step 16: Remove Mock Data

- [x] **Deleted Mock Datasources & Mock Data**: Removed `*MockDataSource` and `*/data/mock/*` files for `auth`, `profile`, `check_in`, `prediction`, and `history`.
- [x] **Removed Feature Flags & DI Branches**: Removed `useMockData`, `useRealAuth`, `useRealProfile`, `useRealCheckIn`, and `useRealHistory` from `lib/core/config/app_config.dart` and `lib/core/di/injection_container.dart`, wiring only the real datasources.
- [x] **Removed Mock Branches & Debug Parameters**:
  - Removed the mock fallback branch and unused `PredictionRepository` dependency from `GetCheckInAvailabilityUseCase` (`lib/features/check_in/domain/usecases/get_check_in_availability_usecase.dart`).
  - Removed the mock submit branch and unused `_isSubmitting` state from `WeeklyCheckInSection` (`lib/features/check_in/presentation/sections/weekly_check_in_section.dart`).
  - Removed the `AppConfig.useRealCheckIn` guard and unused `app_config.dart` import from `ResultContentSection` (`lib/features/prediction/presentation/sections/result_content_section.dart`).
  - Removed `simulateEmpty` across `HistoryRemoteDataSource`, `HistoryRealDataSource`, `HistoryRepository`, `HistoryRepositoryImpl`, `GetHistoryUseCase`, and `HistoryCubit`.
- [x] **Updated Tests & Docs**: Updated `test/widget_test.dart` to remove mock DI flags and use a local fake `CheckInRepository` for `GetCheckInAvailabilityUseCase`, and updated `APP_SPEC.md` and `PROGRESS.md`.


# Progress — Step 17: Package Name & App Icon Configuration

- [x] **Package Name / Bundle ID Verification & Updates**:
  - Verified `android/app/build.gradle.kts` (`namespace` and `applicationId`), `android/app/src/main/kotlin/com/mesh247/app/MainActivity.kt` (`package com.mesh247.app`), `android/app/src/main/AndroidManifest.xml` (`android:label="mesh 24/7"`), and `ios/Runner.xcodeproj/project.pbxproj` (`PRODUCT_BUNDLE_IDENTIFIER = com.mesh247.app` / `com.mesh247.app.RunnerTests`) were already configured from Step 11.
  - Updated remaining `com.example.mesh24` identifiers to `com.mesh247.app` in `macos/Runner/Configs/AppInfo.xcconfig`, `macos/Runner.xcodeproj/project.pbxproj`, and `linux/CMakeLists.txt`.
- [x] **App Icon Configuration**:
  - Verified `assets/icon/app_icon.png` and `assets/icon/app_icon_foreground.png` exist.
  - Added `flutter_launcher_icons: ^0.14.3` under `dev_dependencies` and configured `flutter_launcher_icons` in `pubspec.yaml` (`android: true`, `ios: true`, `image_path: "assets/icon/app_icon.png"`, `adaptive_icon_background: "#1D2B4F"`, `adaptive_icon_foreground: "assets/icon/app_icon_foreground.png"`).
- [ ] **Generate Icons**: Run `flutter pub get` and `dart run flutter_launcher_icons` to generate the Android and iOS launcher icons.


# Progress — Step 18: Android Release Readiness

- [x] **Main Manifest Permissions & Cleartext Traffic**: Verified `android/app/src/main/AndroidManifest.xml` already includes `<uses-permission android:name="android.permission.INTERNET"/>`, `android:usesCleartextTraffic="true"`, and the `TODO` comment to remove cleartext traffic when the backend moves to HTTPS.
- [x] **Debug-Only Logging**: Verified `DioConsumer` (`lib/core/api/dio_consumer.dart`) attaches `_RedactedLogInterceptor` only under `if (kDebugMode)` (with `requestHeader: false`, `responseHeader: false`, and OTP/password-reset request body redaction), and `ErrorHandler` (`lib/core/error/error_handler.dart`) guards `debugPrint` with `kDebugMode`. Release builds print nothing.
- [x] **Release Build Config**: Verified `android/app/build.gradle.kts` (`buildTypes.release`) keeps `signingConfig = signingConfigs.getByName("debug")` with `isMinifyEnabled` and `isShrinkResources` unset (disabled by default, no ProGuard files in `android/`), so R8 will not strip `flutter_secure_storage`.
- [x] **No Debug Banners, Test Screens, or Debug Flags**: Verified `debugShowCheckedModeBanner: false` in `lib/main.dart`, no test routes in `lib/core/router/routes.dart`, and no debug/mock flags in `lib/core/config/app_config.dart` or `lib/`.