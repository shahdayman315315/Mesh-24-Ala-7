# Mesh 24/7 — API Contracts
**Version:** 0.1 — Draft for review  
**Status:** Proposed contract; route names and response conventions must be aligned with the extracted `ARCHITECTURE_BLUEPRINT.md` before implementation.

> This document defines the proposed contract between the Flutter client and the ASP.NET Core backend. It does not expose the FastAPI ML service to Flutter. All routes below are provisional and use `/api/v1` as a suggested version prefix.

## 1. Contract Principles

- Flutter communicates only with the ASP.NET Core API.
- ASP.NET Core authenticates the employee and derives the owner ID from the authenticated principal.
- The client must not send a trusted `userId` to select whose data is read or modified.
- All timestamps are returned in UTC ISO 8601 format.
- Check-in answers are immutable after successful submission.
- A retry targets the existing Check-in ID; it never creates another Check-in.
- The backend stores the Check-in and its profile snapshot before calling FastAPI.
- FastAPI credentials remain in backend configuration and are never returned to Flutter.
- Internal application handlers use `Result<T>`; successful API responses return unwrapped DTOs directly, and API error responses use standard `ProblemDetails` (RFC 7807 / RFC 9457). Pagination style and final route prefix remain open items below.

## 2. Authentication

These routes are suggested only. Exact implementation depends on the authentication approach used in the legacy project.

| Method | Proposed route | Purpose |
|---|---|---|
| POST | `/api/v1/auth/register` | Create an account |
| POST | `/api/v1/auth/login` | Sign in |
| POST | `/api/v1/auth/refresh` | Refresh access token, if supported |
| POST | `/api/v1/auth/forgot-password` | Request password reset |
| POST | `/api/v1/auth/reset-password` | Complete password reset |
| POST | `/api/v1/auth/logout` | Revoke refresh token/session, if supported |

Registration fields expected from the current UI:
```json
{
  "fullName": "Alex Morgan",
  "email": "alex@example.com",
  "password": "StrongPassword123!",
  "acceptedTerms": true,
  "acceptedPrivacyPolicy": true
}
```

The API must never return a password or password hash. Whether terms acceptance stores a policy version and timestamp remains an open decision.

## 3. Work Profile

All routes require authentication.

### GET `/api/v1/work-profile`
Returns the signed-in employee's current profile.

Example response:
```json
{
  "gender": "Female",
  "companyType": "Product",
  "designation": 2,
  "workHoursPerDay": 8,
  "wfhSetupAvailable": "Yes",
  "isComplete": true,
  "updatedAtUtc": "2026-12-09T12:30:00Z"
}
```

### PUT `/api/v1/work-profile`
Creates or updates the current employee's profile. `PUT` is proposed because the UI edits the complete profile as one resource. If partial updates are required, revisit whether `PATCH` is more suitable.

Example request:
```json
{
  "gender": "Female",
  "companyType": "Product",
  "designation": 2,
  "workHoursPerDay": 8,
  "wfhSetupAvailable": "Yes"
}
```

Validation:
- `gender`: `Female` or `Male`.
- `companyType`: `Product` or `Service`.
- `designation`: integer 0–5.
- `wfhSetupAvailable`: stored as `bool` internally and mapped to `"Yes"` or `"No"` in ML requests (API wire format alignment with Flutter to be finalized).
- `workHoursPerDay`: range and decimal precision are TBD.
- ML-related Work Profile fields must be populated before a user can create a Check-in.
- The API must not accept or infer a user ID from the request body.

## 4. Check-ins

All routes require authentication.

### POST `/api/v1/check-ins`
Creates a new immutable Check-in and captures the current Work Profile snapshot.

Example request:
```json
{
  "mentalFatigueScore": 6.5,
  "resourceAllocation": 7
}
```

The request does not contain profile fields or `userId`. The backend reads the current Work Profile and snapshots it atomically with the Check-in.

Suggested response (`201 Created`):
```json
{
  "checkInId": "8a8f0a20-2bd7-4d11-9d57-4a3a1d0a1111",
  "submittedAtUtc": "2026-12-09T13:10:00Z",
  "mentalFatigueScore": 6.5,
  "resourceAllocation": 7,
  "processingStatus": "Completed",
  "prediction": {
    "burnRateScore": 0.557476,
    "riskLevel": "Moderate",
    "modelName": "ExtraTreesRegressor",
    "modelVersion": "1.0",
    "explanationStatus": "available",
    "explanations": [
      {
        "feature": "Mental Fatigue Score",
        "shapValue": 0.128816,
        "direction": "increases_prediction"
      },
      {
        "feature": "Designation",
        "shapValue": -0.023518,
        "direction": "decreases_prediction"
      }
    ],
    "imputedFeatures": [],
    "note": "SHAP values explain model predictions and do not establish causality."
  }
}
```

**Approved MVP Behavior:** Prediction processing executes synchronously for the MVP. Whenever the `CheckIn` is successfully persisted, `POST /api/v1/check-ins` returns **HTTP `201 Created`**—even if ML processing fails—returning the Check-in DTO with `processingStatus` (e.g., `"Completed"` or `"Failed"`) and `prediction: null` on failure so Flutter can retry that `checkInId`.

Validation:
- `mentalFatigueScore`: numeric 0–10.
- `resourceAllocation`: integer 1–10.
- The application UI currently requires both values. Nulls should not be accepted from Flutter unless the product explicitly changes this rule.
- Multiple intentional Check-ins per week are allowed.
- Protect against accidental duplicate taps using an idempotency key if supported by the chosen architecture. This must not become a one-check-in-per-week restriction.

### GET `/api/v1/check-ins`
Returns the signed-in employee's Check-in history, newest first.

Suggested query parameters:
- `page`
- `pageSize`
- `status` (optional)

Example response:
```json
{
  "items": [
    {
      "checkInId": "8a8f0a20-2bd7-4d11-9d57-4a3a1d0a1111",
      "submittedAtUtc": "2026-12-09T13:10:00Z",
      "processingStatus": "Completed",
      "burnRateScore": 0.557476,
      "riskLevel": "Moderate",
      "topFactor": "Mental Fatigue Score"
    },
    {
      "checkInId": "d193e1a1-81f1-4fd1-b2c2-7c2d7d3f2222",
      "submittedAtUtc": "2026-12-08T09:00:00Z",
      "processingStatus": "Failed",
      "burnRateScore": null,
      "riskLevel": null,
      "topFactor": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 2
}
```

### GET `/api/v1/check-ins/{checkInId}`
Returns one Check-in owned by the current employee, including its answers, captured profile snapshot, processing status, and prediction if available.

If the ID does not belong to the current employee, return the same not-found behavior used for a nonexistent resource. Do not reveal another employee's record.

### POST `/api/v1/check-ins/{checkInId}/retry`
Retries prediction processing for the same saved Check-in and its original profile snapshot.

Rules:
- Only retry a Check-in owned by the authenticated employee.
- Do not create a new Check-in.
- Do not replace the saved profile snapshot with the employee's current profile.
- Reject or safely handle a retry while another attempt is already processing.
- Retry eligibility, attempt limit, and backoff remain TBD.

## 5. Dashboard

### GET `/api/v1/dashboard`
Returns the data needed for the Home screen in one request.

Suggested response:
```json
{
  "latestCheckIn": {
    "checkInId": "8a8f0a20-2bd7-4d11-9d57-4a3a1d0a1111",
    "submittedAtUtc": "2026-12-09T13:10:00Z",
    "processingStatus": "Completed"
  },
  "latestPrediction": {
    "checkInId": "8a8f0a20-2bd7-4d11-9d57-4a3a1d0a1111",
    "predictedAtUtc": "2026-12-09T13:10:02Z",
    "burnRateScore": 0.557476,
    "riskLevel": "Moderate"
  },
  "previousPrediction": {
    "burnRateScore": 0.512300,
    "riskLevel": "Moderate"
  },
  "nextCheckInAtUtc": null
}
```

Important:
- `latestCheckIn` is the newest submitted Check-in, regardless of status.
- `latestPrediction` is the newest successfully completed prediction.
- A newer Pending or Failed Check-in must not replace the previous successful result.
- `nextCheckInAtUtc` is provisional until the product defines the cadence and timezone behavior.
- The exact meaning and calculation of the change indicator must be confirmed.

## 6. Prediction History / Detail

The history list can be served by `GET /api/v1/check-ins`; a separate `/predictions` route is not required unless the UI or legacy conventions justify it.

The Check-in detail endpoint should return:
- Submission date/time.
- Check-in answers.
- Profile snapshot at submission time.
- Processing status.
- Prediction score and backend-calculated risk level, if completed.
- SHAP explanation entries and explanation status, if available.
- Model name/version and model note, if useful to the UI.

The API must not describe SHAP contributions as causes or as medical/clinical explanations.

## 7. Privacy and Data Actions

All routes require authentication and must operate only on the current employee's data.

| Method | Proposed route | Purpose |
|---|---|---|
| GET | `/api/v1/privacy/data-export` | Download the employee's data |
| DELETE | `/api/v1/privacy/my-data` | Start the data deletion flow |

These are placeholders, not final semantics.

Before implementation, decide:
- Export format: JSON or CSV (PDF is not recommended as the primary machine-readable export).
- Export scope: account/profile/check-ins/snapshots/predictions/explanations and relevant timestamps.
- Whether Delete My Data deletes only application data or also the account.
- Whether re-authentication or explicit confirmation is required.
- How security logs, backups, and legally required records are handled.
- Whether deletion is immediate or asynchronous.

Do not implement destructive deletion until these rules are approved.

## 8. Standard Error Contract — Approved (`ProblemDetails`)

API error responses use ASP.NET Core standard `ProblemDetails` / `ValidationProblemDetails` (while successful responses return DTOs directly and Application handlers use `Result<T>` internally). Example validation error shape:
```json
{
  "type": "validation_error",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "mentalFatigueScore": [
      "Mental Fatigue Score must be between 0 and 10."
    ]
  },
  "traceId": "00-..."
}
```

Suggested status mapping:
- `400 Bad Request`: validation failure.
- `401 Unauthorized`: missing/invalid authentication.
- `404 Not Found`: resource does not exist or is not owned by current user.
- `409 Conflict`: invalid state transition or an attempt already in progress.
- `429 Too Many Requests`: rate limit, if enabled.
- `500 Internal Server Error`: unexpected backend failure.
- Note on ML failure during `POST /api/v1/check-ins`: once the Check-in is persisted, return `201 Created` with `processingStatus: "Failed"` (and `prediction: null`) so the client can retry the saved `checkInId`, rather than returning `502`/`503`.

Never return stack traces, API keys, internal URLs, or raw upstream exception details to Flutter.

## 9. Backend-to-FastAPI Contract (Internal Only)

The ASP.NET Core backend calls the ML service. This is not a Flutter endpoint.

`POST /predict`:
- Header: `X-API-Key: <server-side secret>`
- JSON body uses exact snake_case keys:
```json
{
  "gender": "Female",
  "company_type": "Product",
  "wfh_setup_available": "Yes",
  "designation": 2,
  "resource_allocation": 7,
  "mental_fatigue_score": 6.5
}
```

Do not send `work_hours_per_day`, employee identifiers, or other unsupported properties. Keep both numeric keys present if the internal service contract allows null values. The current app form requires values, so normal app requests should send non-null numbers.

The backend must validate and safely deserialize the response. It should persist the raw numeric prediction and explanation data, then derive the product risk category using the approved configurable thresholds.

## 10. Open Contract Decisions

1. Confirm route naming and version prefix against the legacy project.
2. Confirm authentication endpoints and token response shape.
3. *(Resolved for MVP)* Synchronous ML processing is used.
4. *(Resolved for MVP)* Return HTTP `201 Created` when Check-in is persisted, even if ML fails, including `processingStatus` so the client can retry.
5. *(Partially resolved)* Use `Result<T>` internally, unwrapped DTOs on success, and `ProblemDetails` on errors; pagination defaults/limits remain TBD.
6. Confirm idempotency-key support.
7. Confirm retry authorization, limit, and backoff.
8. Finalize risk thresholds and numeric rounding/display rules.
9. Finalize explanation display policy and user-facing feature labels.
10. Finalize data export and deletion semantics.
11. Confirm whether dashboard and history can share existing query patterns in the legacy architecture.

## 11. Implementation Gate

Do not generate controllers, DTOs, database migrations, or Flutter integration code from this draft yet.

First:
1. Review `ARCHITECTURE_BLUEPRINT.md` from the legacy project.
2. Align endpoint naming, DTO conventions, validation, error handling, authentication, pagination, and dependency injection with that blueprint.
3. Resolve the open decisions that affect API behavior.
4. Approve this contract as the shared backend/Flutter agreement.
