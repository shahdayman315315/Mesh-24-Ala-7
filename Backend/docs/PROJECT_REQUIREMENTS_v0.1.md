# Mesh 24/7 — Project Requirements
**Version:** 0.1 — Draft for review  
**Status:** Not yet implementation-ready  
**Purpose:** Describe the currently agreed employee-facing application scope based on the Figma screens, ML handover, and decisions confirmed during discussion.

> This document is a working requirements baseline. Items marked **TBD** must be resolved before the implementation plan is finalized. The old proposal is not treated as the source of truth for features that are absent from the current UI.

## 1. Product Scope

Mesh 24/7 is an employee-facing application that lets an employee submit work-related profile information and recurring check-ins, receive an ML-generated Burn Rate estimate with explanations, and review their own history.

The current implementation scope is the employee-facing flow shown in Figma. Do not add manager/HR dashboards, organization-wide analytics, clustering, or other proposal-only features unless separately approved.

## 2. User Journey

1. User creates an account or signs in.
2. A new user completes their Work Profile.
3. User reaches the Home dashboard.
4. User submits a Check-in.
5. Backend saves the Check-in and profile snapshot.
6. Backend requests a prediction from the FastAPI ML service.
7. User views the prediction and its explanations when processing succeeds.
8. User can review previous check-ins and predictions in History.
9. User can view/edit their Work Profile and use privacy/data actions.

## 3. Authentication

The UI includes:
- Create Account.
- Sign In.
- Forgot Password / Reset Password.
- Sign Out.
- Terms and Privacy Policy consent during registration.

Expected account data includes full name, work email, and password credential managed securely by the authentication system.

**TBD:** Email verification requirement, password reset email provider/configuration, account lockout policy, and whether terms acceptance requires storing a version/timestamp.

## 4. Work Profile

The profile form includes:

| Field | UI values / format | ML input? |
|---|---|---|
| Gender | Female / Male | Yes |
| Company Type | Service / Product | Yes |
| Job Level / Designation | Integer 0–5 | Yes |
| Work Hours per Day | Numeric / hours value | No |
| Work-from-home Setup | Yes / No | Yes |

Rules:
- Work Profile belongs to the authenticated user.
- User can view and update their profile.
- Work Hours per Day is stored and displayed, but is not sent to the current ML model.
- Profile fields (including Work Hours per Day for historical reference) are copied into a snapshot for every submitted Check-in, though Work Hours per Day is never sent to the ML model.
- Profile changes apply to future Check-ins; they do not rewrite previous snapshots.
- ML-related Work Profile fields are required before allowing Check-in creation.

**TBD:** Exact allowed precision/range for Work Hours per Day; user-facing labels for Designation values 0–5; whether Work Hours per Day is also required before Check-in is enabled.

## 5. Weekly Check-in

The current Figma Check-in form includes:

| Field | Allowed value |
|---|---|
| Mental Fatigue Score | Number from 0 to 10 |
| Resource Allocation | Whole number from 1 to 10 |

The UI indicates that Work Hours per Day is taken from the saved profile, but the current ML model does not accept Work Hours. It remains profile information only and must not be sent as an extra ML field.

Rules:
- User may submit more than one Check-in in a week.
- Each submission creates a distinct Check-in record.
- A submitted Check-in is immutable through the application; user cannot edit its answers.
- Each Check-in stores a snapshot of the profile values used at submission time.
- Check-in must be persisted before calling the ML service.

## 6. Prediction Processing

After saving a Check-in, the backend sends the supported model features to FastAPI.

The model response includes:
- Continuous Burn Rate prediction.
- Model name and version.
- Explanation status.
- SHAP explanations (normally six feature contributions).
- Imputed feature names.
- A note that SHAP explanations are not causal evidence.

The backend stores the prediction and explanation data associated with the Check-in.

If the ML call fails:
- Do not discard the Check-in.
- Preserve the saved answers and profile snapshot.
- Mark prediction processing as failed/retryable.
- Allow retry for the same Check-in.
- A retry must not create another Check-in.

Suggested processing lifecycle: `Pending` → `Processing` → `Completed` or `Failed`.

Approved MVP decisions:
- Synchronous ML processing is used for the MVP.
- Attempt information is stored on the Check-in record (no separate `PredictionAttempt` table).
- Each Check-in has at most one successful Prediction.
- When a Check-in is persisted, the API returns HTTP `201` even if ML processing fails, including its processing status so the client can retry.

**TBD:** Retry limits/backoff and whether retry is user-triggered or automatic.

## 7. Risk Classification

FastAPI returns a numeric Burn Rate score; it does not return Low/Moderate/High.

The .NET backend will calculate a display risk category using configurable thresholds.

Thresholds are not yet approved. They must be reviewed against the model's output distribution and documented as product-defined operational bands, not as clinically validated or scientifically established diagnostic boundaries.

## 8. Prediction Result & Explanations

The current Figma result screen must be revised to match the actual model output.

The model's six explainable input features are:
1. Gender
2. Company Type
3. WFH Setup
4. Designation
5. Resource Allocation
6. Mental Fatigue Score

Work Hours must not be shown as an ML explanation because it is not a model feature.

SHAP values are signed contributions in Burn Rate units. Positive values increase the prediction relative to the model baseline; negative values decrease it. They do not establish causation.

**TBD:** Whether the UI shows all six explanations or only the top three; exact user-friendly wording; whether the UI requires a waterfall chart (the current API response does not include `base_value`).

## 9. Home Dashboard

The dashboard design includes:
- Latest Burn Rate estimate.
- Risk category.
- Last Check-in / estimate date.
- Change compared with the previous result.
- Next Check-in information.
- Action to start a new Check-in.

Important distinction:
- **Latest Check-in** means the most recently submitted Check-in, regardless of processing status.
- **Latest Prediction** means the latest successfully completed prediction.
- A pending or failed newer Check-in must not replace the last completed prediction on the dashboard.

**TBD:** Definition/calculation of Next Check-in and exact comparison semantics (previous completed prediction vs. immediately preceding Check-in).

## 10. History

History design includes:
- Historical estimates.
- Date / relative time.
- Burn Rate score.
- Risk category.
- Top contributing factor.
- Trend chart.

For users with no completed prediction, show the designed empty state and a way to start a Check-in.

A failed/pending Check-in may be represented with its processing status, but must not be displayed as a completed estimate.

## 11. Profile, Privacy & Data

The Profile screen includes:
- View profile.
- Edit profile.
- Download My Data.
- Delete My Data.
- Sign Out.
- Privacy statement that individual results are private and not shared with the employer or used for evaluation.

Authorization requirements:
- Every user-owned query and mutation must be scoped to the authenticated user.
- Do not trust a user ID supplied by the client to authorize access.
- A user must never access another user's profile, check-ins, predictions, or history.

**TBD:** Exact export format and scope; delete-account vs. delete-data semantics; confirmation/re-authentication; treatment of audit/security logs; deletion retention and backup policy.

## 12. ML Service Contract — Current Known Facts

The backend calls FastAPI server-to-server. Flutter must never call FastAPI directly and must never receive the ML API key.

Current model input fields:
- `gender`: optional; `Female` or `Male` (or null/omitted per service contract).
- `company_type`: required; `Product` or `Service`.
- `wfh_setup_available`: required; `Yes` or `No`.
- `designation`: required integer 0–5.
- `resource_allocation`: required key; integer 1–10 or null.
- `mental_fatigue_score`: required key; number 0–10 or null.

Important serialization rules:
- Preserve exact snake_case JSON field names.
- Do not send unsupported fields such as `work_hours_per_day`, employee ID, or unrelated profile data.
- `resource_allocation` and `mental_fatigue_score` keys must be present even when their values are null.
- Keep `X-API-Key` server-side in configuration/environment variables.
- `/health` is public; `/predict` requires `X-API-Key`.

The current model is an `ExtraTreesRegressor`, not a classification model. Its output is a continuous score. The .NET backend is responsible for the application's risk label.

## 13. Non-Functional Requirements

- Secure password handling through the selected authentication framework.
- JWT-protected user endpoints.
- Per-user data isolation.
- Secrets stored outside source control.
- Server-side ML API key only.
- Validation at API boundaries.
- Predictable error responses for Flutter.
- Logging that does not expose passwords, tokens, API keys, or sensitive check-in content.
- Database migrations and reproducible local setup.
- Automated tests for ownership authorization, check-in immutability, snapshot consistency, and ML failure/retry behavior.

## 14. Explicitly Out of Scope Unless Approved

- Employer/HR access to individual employee predictions.
- Manager dashboard or organization-wide analytics.
- Clustering and other proposal-only ML modules.
- Direct Flutter-to-FastAPI communication.
- Treating Burn Rate as a medical diagnosis.
- Claiming SHAP factors are causes.
