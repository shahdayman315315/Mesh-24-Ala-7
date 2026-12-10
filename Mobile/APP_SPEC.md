# mesh 24/7: App Spec

Mobile app for the employee (not HR). Predicts Burn Rate (0 to 1) and explains it with SHAP.
Language: English only.

## Screens (16)
Splash, Onboarding, Sign in, Create account, Forgot password, Verify reset OTP, Reset password, Work profile, Home, Weekly check-in, Calculating, Result and explanation, History, History (empty), Profile, Error.

## Navigation
- Bottom navigation bar has 4 tabs: Home, Check-in, History, Profile.

## Flow
Splash -> Onboarding -> Sign in / Create account -> Work profile (once) -> Home -> Weekly check-in -> Calculating -> Result -> History.

## Inputs (7)
Profile (filled once, editable later): Gender (Female / Male), Company type (Service / Product), Job level (0 to 5), Work hours, WFH setup (Yes / No).
Weekly check-in: Mental Fatigue score (0 to 10), Resource Allocation (1 to 10).

## Output
Burn Rate between 0 and 1.
Levels: Low / Moderate / High (thresholds 0.35 and 0.60, temporary).
Result screen shows top factors from SHAP. Wording must say "contribution to the prediction", never "cause".

## Check-in rule & states
- There is NO fixed weekday window.
- First check-in is open immediately. After submitting, the next check-in opens 7 days after the last submission (`AppConfig.checkInIntervalDays`) and stays open until submitted.
- Check-in tab states:
  - **Open**: shows the weekly check-in form.
  - **Already submitted**: shows the next open date and a button to view the latest result.
  - Note: a "locked" UI state exists in the codebase (`CheckInStatusState` / `HomeCheckInCard`) but is currently unused by the real availability logic.
- A check-in counts as submitted only if the prediction succeeded and was saved (submit + prediction must be one atomic operation on the backend, or rolled back on failure).
- Weekly reminder notification when the check-in opens is planned (not built yet).

## Error screen & error handling
- Two user-facing error types (`AppErrorType`):
  - **Connection** (`NetworkFailure`, `TimeoutFailure`): prompts the user to check their connection and try again.
  - **Generic** (all other failures): shows a calm generic error message without raw exceptions or stack traces.
- Where errors appear:
  - **Calculating -> Error screen**: failed predictions navigate to `ErrorView` with `"Try again"` (returns to Weekly check-in) and `"Back to home"`.
  - **History / Profile load**: failures can show `ErrorView` or inline retry states; `"Try again"` reloads the originating screen.
  - **Result / Profile save**: safe inline error or toast feedback without leaving the user on a broken screen.

## Data
- History is wired to the real backend:
  - `GET /api/check-ins?page=1&pageSize=20&status=` -> returns `{ items, page, pageSize, totalCount }` ordered newest to oldest. The History list paginates on scroll and supports pull-to-refresh; non-completed rows (`Failed` / `Pending`) display a status badge with no percentage and no detail navigation.
  - `GET /api/check-ins/{checkInId}` -> returns full check-in prediction + SHAP explanations, displayed on the existing Result screen via `CheckInModel.fromApiJson` with loading shimmer and friendly error + Retry.
  - The History line chart (`fl_chart`) fetches all pages (`pageSize = 20`) needed to cover the full history, uses only `processingStatus == "Completed"` items with non-null `burnRateScore` sorted oldest to newest, plots `0%–100%` (`burnRateScore * 100`, 2 decimals) against local date without interpolating points, and opens the check-in detail when a point is tapped.
- Check-in, Dashboard, and Result are wired to the real backend:
  - `POST /api/check-ins` -> submits `{ mentalFatigueScore, resourceAllocation }` while the Calculating screen is shown (returns 201 even if `processingStatus != "Completed"` or `prediction == null`, in which case the app navigates to Error and keeps the check-in open).
  - `GET /api/dashboard` -> returns `{ latestCheckIn, latestPrediction, previousPrediction, burnRateScoreDifference }` (all nullable for new users). Availability (7 days from `latestPrediction.submittedAtUtc`) and Home summary/delta are driven by `latestPrediction` and `burnRateScoreDifference` without assuming `latestCheckIn` and `latestPrediction` belong to the same check-in.
  - Burn rate levels (`Low` / `Moderate` / `High`) remain computed on the client from `burnRateScore` using `AppConfig` thresholds (`0.35` / `0.60`), and SHAP factors use `displayName` ordered by `displayOrder` (excluding `Work Hours Per Day`).
- Auth is wired to the real backend (base URL in `AppConfig.baseUrl = http://mesh24ala7.runasp.net`):
  - `POST /api/auth/register` -> creates account (201, no tokens), then auto-calls `POST /api/auth/login` and routes new users to Work profile.
  - `POST /api/auth/login` -> returns `accessToken`, `refreshToken`, and UTC expiries.
  - `POST /api/auth/refresh` -> rotates `refreshToken` (called once under a lock on 401 from protected endpoints, and on Splash if access token is expired while refresh token is valid).
  - `POST /api/auth/logout` -> revokes `refreshToken`; local tokens are always cleared and the user is navigated to Sign in even if the request fails.
  - `POST /api/auth/forgot-password` -> sends a 6-digit Email OTP (generic 200 response; no Bearer token).
  - `POST /api/auth/verify-reset-otp` -> verifies `{ email, otp }` before proceeding to New Password (no Bearer token; email and OTP kept only in `AuthCubit` memory).
  - `POST /api/auth/reset-password` -> resets password with `{ email, otp, newPassword, confirmNewPassword }` (no Bearer token), clears in-memory flow state, and returns to Sign in.
- Profile & Work profile are wired to the real backend (Bearer attached by `AuthInterceptor`):
  - `GET /api/profile/me` -> returns `{ fullName, email, createdAtUtc, workProfile }` (`workProfile` may be `null`; 404 if not created). Cached in `ProfileCubit` in memory across tab switches; refetched after login and after work profile edits.
  - `POST /api/work-profile` -> creates work profile (201); on 409 (already exists), falls back to `PUT /api/work-profile/me`.
  - `GET /api/work-profile/me` -> returns work profile (404 if none).
  - `PUT /api/work-profile/me` -> updates work profile (200), then refreshes `/api/profile/me`.
  - **Routing rule (`hasCompletedWorkProfile`)**: After sign in and on Splash session restore, `GET /api/profile/me` is called; if 404 or `workProfile == null` -> Work profile, otherwise -> Home.
  - **Ranges TODO**: `designation` (`jobLevelMin = 0..jobLevelMax = 5`) and `workHoursPerDay` (`workHoursMin = 1..workHoursMax = 16`) in `AppConfig` are unconfirmed with the team; backend accepts `0` for both, so validation is enforced on the client.
