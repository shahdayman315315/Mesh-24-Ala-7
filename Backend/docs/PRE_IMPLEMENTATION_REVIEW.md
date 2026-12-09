# Mesh 24/7 — Pre-Implementation Backend Technical Review

**Date:** 2026-12-09  
**Review Type:** Documentation & Architecture Readiness Review Only (no code, solution files, packages, or edits to existing specifications were performed)  
**Workspace Note:** In the current workspace (`c:\Users\ELTOP\source\repos\Mesh 24 Ala 7`), `docs/` and `src/` reside under `Backend/` (`Backend/docs/` and `Backend/src/`). Accordingly, this report is saved at `Backend/docs/PRE_IMPLEMENTATION_REVIEW.md`.

## Reviewed Source Documents

1. `PROJECT_REQUIREMENTS_v0.1.md`
2. `BUSINESS_RULES_v0.1.md`
3. `DATABASE_DESIGN_DRAFT_v0.1.md`
4. `API_CONTRACTS_DRAFT_v0.1.md`
5. `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md`
6. `BACKEND_IMPLEMENTATION_GUIDE.md`

## Classification Legend Used Throughout This Report

- **[Confirmed]**: Explicitly agreed across the product/technical specifications.
- **[Assumption / Technical Recommendation]**: Proposed in draft technical rules (`BUSINESS_RULES_v0.1.md` §B) or `BACKEND_IMPLEMENTATION_GUIDE.md` without formal product sign-off yet.
- **[Unresolved / TBD]**: Open product, database, API, or ML decision requiring explicit resolution before coding or before implementing the relevant feature.

---

## 1. Requirements Understanding

### 1.1 Project Purpose & Scope
- **[Confirmed]** Mesh 24/7 is an employee-facing mobile application whose ASP.NET Core (`.NET 8`) backend manages employee accounts, Work Profile data, recurring Check-ins, ML-generated Burn Rate estimates with SHAP explanations, historical tracking, and privacy/data actions (`PROJECT_REQUIREMENTS_v0.1.md` §1, `BACKEND_IMPLEMENTATION_GUIDE.md` §1.1).
- **[Confirmed]** Strictly out of scope unless separately approved: employer/HR access to individual employee predictions, manager dashboards, organization-wide analytics, clustering or other proposal-only ML modules, direct Flutter-to-FastAPI communication, framing Burn Rate as a medical/clinical diagnosis, and presenting SHAP values as causal proof (`PROJECT_REQUIREMENTS_v0.1.md` §1, §14; `BUSINESS_RULES_v0.1.md` BR-15; `BACKEND_IMPLEMENTATION_GUIDE.md` §1.3).

### 1.2 Main User Journey
**[Confirmed]** (`PROJECT_REQUIREMENTS_v0.1.md` §2):
1. Employee registers an account (accepting Terms and Privacy Policy) or signs in.
2. New employee completes their Work Profile.
3. Employee views the Home Dashboard.
4. Employee submits a Check-in (`MentalFatigueScore`, `ResourceAllocation`).
5. Backend persists the immutable Check-in and a Work Profile snapshot.
6. Backend calls the FastAPI ML service server-to-server for a Burn Rate prediction and SHAP explanations.
7. When processing succeeds, the employee views the Burn Rate estimate, backend-derived risk category, and explanations.
8. Employee reviews past check-ins, predictions, and trends in History.
9. Employee views/edits their Work Profile and accesses privacy/data actions (Download My Data, Delete My Data, Sign Out).

### 1.3 Core Features
- **Authentication** (`PROJECT_REQUIREMENTS_v0.1.md` §3; `API_CONTRACTS_DRAFT_v0.1.md` §2):
  - **[Confirmed]** Create Account (full name, work email, password, terms/privacy consent), Sign In, Forgot/Reset Password, Sign Out.
  - **[Unresolved / TBD]** Email verification, reset email provider and delivery mechanism (OTP vs. token), lockout policy, terms/privacy version + timestamp persistence, and refresh token / logout revocation support.
- **Work Profile** (`PROJECT_REQUIREMENTS_v0.1.md` §4; `BUSINESS_RULES_v0.1.md` BR-02, BR-03, BR-04):
  - **[Confirmed]** Belongs to the authenticated user; viewable and editable; contains 5 fields: `Gender` (`Female`/`Male`), `CompanyType` (`Product`/`Service`), `Designation` (integer `0–5`), `WorkHoursPerDay` (stored and displayed only; never sent to ML), and `WfhSetupAvailable` (`Yes`/`No`).
  - **[Confirmed]** Profile changes affect future Check-ins only and never rewrite historical snapshots.
  - **[Unresolved / TBD]** `WorkHoursPerDay` allowed range/precision/units, `Designation` 0–5 user-facing labels, and whether full profile completeness is mandatory before submitting a Check-in.
- **Weekly Check-in** (`PROJECT_REQUIREMENTS_v0.1.md` §5; `BUSINESS_RULES_v0.1.md` BR-05 to BR-08):
  - **[Confirmed]** Captures `MentalFatigueScore` (`0–10`) and `ResourceAllocation` (whole number `1–10`). Multiple Check-ins per week are allowed (no per-week uniqueness constraint). Submitted Check-ins are immutable through the app. Each Check-in captures a Work Profile snapshot and is persisted before calling ML.
  - **[Unresolved / TBD]** Accidental double-tap `Idempotency-Key` support and whether null Check-in numeric inputs are ever accepted from Flutter.
- **Prediction Processing & Retry** (`PROJECT_REQUIREMENTS_v0.1.md` §6; `BUSINESS_RULES_v0.1.md` BR-09, BR-10, BR-16, BR-17):
  - **[Confirmed]** Processing lifecycle uses `Pending` → `Processing` → `Completed` or `Failed`. On ML failure, the Check-in and snapshot are retained and can be retried for the same Check-in without creating a second Check-in or altering the original snapshot.
  - **[Assumption / Technical Recommendation]** Record `PredictionAttempt` audit rows (`BUSINESS_RULES_v0.1.md` BR-16) and prevent concurrent retries with an atomic status transition (`BR-17`).
  - **[Unresolved / TBD]** Synchronous inline vs. background worker execution, retry limits/backoff, manual vs. automatic retry, and retaining latest prediction only vs. multi-attempt/multi-version predictions.
- **Risk Classification** (`PROJECT_REQUIREMENTS_v0.1.md` §7; `BUSINESS_RULES_v0.1.md` BR-14):
  - **[Confirmed]** FastAPI returns only a continuous regression score; the .NET backend computes `Low` / `Moderate` / `High` via configurable operational thresholds (not clinical/diagnostic boundaries).
  - **[Unresolved / TBD]** Exact numeric threshold boundaries, inclusivity, and rounding rules.
- **Prediction Result & Explanations** (`PROJECT_REQUIREMENTS_v0.1.md` §8; `BUSINESS_RULES_v0.1.md` BR-13):
  - **[Confirmed]** Aligned with the 6 model input features (`Gender`, `Company Type`, `WFH Setup`, `Designation`, `Resource Allocation`, `Mental Fatigue Score`). `WorkHoursPerDay` must never appear as an ML explanation. SHAP values are signed contributions in Burn Rate units and are not causal evidence.
  - **[Unresolved / TBD]** Displaying all 6 factors vs. top 3, user-friendly wording, and waterfall chart requirement (since FastAPI does not return `base_value`).
- **Home Dashboard** (`PROJECT_REQUIREMENTS_v0.1.md` §9; `BUSINESS_RULES_v0.1.md` BR-11):
  - **[Confirmed]** Must distinguish `Latest Check-in` (newest submission regardless of status) from `Latest Prediction` (newest `Completed` prediction). A newer `Pending`/`Failed` Check-in must never overwrite the last completed prediction on the dashboard.
  - **[Unresolved / TBD]** `Next Check-in` cadence/timezone calculation and exact comparison semantics for change vs. previous result.
- **History** (`PROJECT_REQUIREMENTS_v0.1.md` §10; `DATABASE_DESIGN_DRAFT_v0.1.md` §6):
  - **[Confirmed]** Shows historical estimates (date/relative time, Burn Rate score, risk category, top contributing factor), trend chart, and empty state when no completed prediction exists. Pending/failed Check-ins may show status but never as completed estimates.
  - **[Unresolved / TBD]** Trend chart endpoint/contract and `topFactor` calculation rule.
- **Profile, Privacy & Data** (`PROJECT_REQUIREMENTS_v0.1.md` §11; `API_CONTRACTS_DRAFT_v0.1.md` §7):
  - **[Confirmed]** Strict per-user data isolation (server-derived `UserId` from JWT claims; never trust client-provided user ID; return `404` on unauthorized resource access). Privacy statement clarifies employer non-access.
  - **[Unresolved / TBD]** Export format (`JSON`/`CSV`) and scope, Delete My Data scope (data-only vs. account deletion), confirmation/re-auth, soft vs. hard delete, and audit/backup retention.

### 1.4 Main Backend Responsibilities
**[Confirmed]** (`PROJECT_REQUIREMENTS_v0.1.md` §12–§13; `BUSINESS_RULES_v0.1.md` §A–§B; `BACKEND_IMPLEMENTATION_GUIDE.md` §1.1–§1.2):
- Serve as the sole backend API for Flutter over HTTPS + JWT Bearer.
- Enforce per-user ownership isolation from authenticated claims (`BR-20`) and non-disclosure (`404` for non-owned IDs).
- Validate inputs at API boundaries and enforce Check-in immutability and snapshot immutability.
- Persist Check-ins and snapshots atomically before invoking FastAPI (`BR-08`), without holding DB transactions open during HTTP calls.
- Act as the confidential server-to-server proxy to FastAPI using a backend-only `X-API-Key`.
- Classify continuous Burn Rate scores into product risk categories, persist predictions/explanations, sanitize errors/logs (no secrets, tokens, API keys, or sensitive check-in content), manage EF Core migrations, and provide automated tests.

### 1.5 ML Integration Workflow
**[Confirmed Logical Sequence]** (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §1–§7; `DATABASE_DESIGN_DRAFT_v0.1.md` §5; `BACKEND_IMPLEMENTATION_GUIDE.md` §10):
1. Authenticate employee and validate submitted Check-in values.
2. Read the employee's current `WorkProfile` in a single consistent read (`BR-18`).
3. Transaction 1: Insert immutable `CheckIn` (`Pending`) and `CheckInProfileSnapshot`, then commit (`BR-08`).
4. Atomically transition `CheckIn` from `Pending` (or `Failed` on retry) to `Processing` and increment `AttemptCount` (`BR-17`).
5. Build the FastAPI `POST /predict` payload strictly from `CheckIn` + `CheckInProfileSnapshot` using exact snake_case keys (`gender`, `company_type`, `wfh_setup_available`, `designation`, `resource_allocation`, `mental_fatigue_score`), keeping both numeric keys present even if null, and omitting `work_hours_per_day` and any extra fields (`extra="forbid"`).
6. Call FastAPI `POST /predict` with `X-API-Key` outside any open DB transaction.
7. On `200 OK` with finite score: classify `RiskLevel`, persist `Prediction`, `PredictionExplanation` rows (when `explanation_status == "available"`), `ImputedFeatures`, and `ModelNote`, and mark `CheckIn` `Completed` in Transaction 2.
8. On failure (HTTP `401`/`422`/`500`/`503`, timeout, network error, malformed/non-finite response): retain `CheckIn` + `CheckInProfileSnapshot`, mark `Failed` with sanitized `LastErrorCode`, and allow snapshot-preserving retry for that same `CheckInId` (never auto-retrying permanent `422` contract errors).

**[Unresolved / TBD]** Whether step 6 runs synchronously inside the HTTP request (`POST /api/v1/check-ins`) or asynchronously via a background worker.

---

## 2. Documentation Consistency

### 2.1 Contradictions Between Documents

| ID | Issue | Conflicting Documents & Sections | Impact |
|---|---|---|---|
| **C-01** | **Profile completeness prerequisite before Check-in** | `PROJECT_REQUIREMENTS_v0.1.md` §4 lists *"whether a profile must be complete before Check-in is enabled"* as **TBD**. `BUSINESS_RULES_v0.1.md` does not enforce it explicitly. However, `DATABASE_DESIGN_DRAFT_v0.1.md` §5 (step 3) & §8, `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §3.2, and `BACKEND_IMPLEMENTATION_GUIDE.md` §10.1 (step 3) require valid non-null `company_type`, `wfh_setup_available`, and `designation`, failing with `400`/`422` if missing. | Ambiguous whether `WorkHoursPerDay` and `Gender` must also be populated before Check-in, and whether missing profile returns `400`, `409`, or `422`. |
| **C-02** | **Dashboard comparison semantics** | `PROJECT_REQUIREMENTS_v0.1.md` §9 and `API_CONTRACTS_DRAFT_v0.1.md` §5 state the previous-result comparison semantics are **TBD**. However, `DATABASE_DESIGN_DRAFT_v0.1.md` §6 and `BACKEND_IMPLEMENTATION_GUIDE.md` §5.1 & §6.3 (`GetLatestTwoCompletedByUserIdAsync`) already hard-specify comparing against the immediately preceding `Completed` prediction. | Could cause rework if product wants comparison against the immediately preceding Check-in or baseline instead. |
| **C-03** | **API success & error envelope mismatch** | `API_CONTRACTS_DRAFT_v0.1.md` §3–§5 illustrate raw/unwrapped JSON DTOs for success responses and §8 proposes `{ type, title, status, errors, traceId }` for errors. `BACKEND_IMPLEMENTATION_GUIDE.md` §5.3 & §8.3 wrap handler outputs in Watad's `Result<T>` (`StatusCode`, `IsSuccess`, `Message`, `Data`, optional `Errors`). | Frontend/backend wire contract cannot be generated until one unified response and error envelope is chosen. |
| **C-04** | **HTTP status code when ML fails on `POST /api/v1/check-ins`** | `API_CONTRACTS_DRAFT_v0.1.md` §4 suggests returning `201` with `Pending`/`Failed` or `202 Accepted`, whereas §8 maps ML dependency failure to `502 Bad Gateway` or `503 Service Unavailable`. `BACKEND_IMPLEMENTATION_GUIDE.md` §8.3 & §10.3 leave this unresolved. | Returning `502`/`503` error envelope without `checkInId` prevents Flutter from knowing the Check-in was saved and offering an immediate Retry action. |
| **C-05** | **FluentValidation pipeline vs. handler DB load order** | `BACKEND_IMPLEMENTATION_GUIDE.md` §2.2 & §5.3 state `ValidationBehavior<,>` runs FluentValidation *before* handlers execute. Yet §10.1 steps 3–4 load `WorkProfile` from the DB in step 3 and then state *"FluentValidation verifies ... non-null profile model inputs"* in step 4. | `ValidationBehavior` only sees the `SubmitCheckInCommand` DTO (`mentalFatigueScore`, `resourceAllocation`), not the `WorkProfile` entity. Profile checks belong in the handler (or an async validator), not standard pre-handler DTO validation. |
| **C-06** | **`PredictionAttempt.Outcome` non-nullable vs. pre-call insert** | `DATABASE_DESIGN_DRAFT_v0.1.md` §2.8 defines `PredictionAttempt.Outcome` as `Succeeded / Failed`. `BACKEND_IMPLEMENTATION_GUIDE.md` §10.1 step 7 writes *"Record `PredictionAttempt` start"* before calling FastAPI. | If `PredictionAttempt` is inserted before the HTTP call, `Outcome` must be nullable or include an `InProgress`/`Pending` enum value. |
| **C-07** | **Snapshot contents (`WorkHoursPerDay` inclusion)** | `PROJECT_REQUIREMENTS_v0.1.md` §4 says *"Profile fields used by the model are copied into a snapshot"* (`WorkHoursPerDay` is not used by the model). Conversely, `DATABASE_DESIGN_DRAFT_v0.1.md` §2.4, `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §3.2, and `BACKEND_IMPLEMENTATION_GUIDE.md` §4.2 & §10.1 include `WorkHoursPerDay` in `CheckInProfileSnapshot`. | Need confirmation that `WorkHoursPerDay` is intentionally snapshotted for historical display even though excluded from ML payloads. |
| **C-08** | **`ProcessingStatus` ownership (`CheckIn` vs. `PredictionAttempt`)** | `DATABASE_DESIGN_DRAFT_v0.1.md` §2.3 & `BACKEND_IMPLEMENTATION_GUIDE.md` §4.2 store `ProcessingStatus` (`Pending`/`Processing`/`Completed`/`Failed`) directly on `CheckIn`. `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §6 steps 4 & 6 describe creating a *"prediction-processing record/attempt with status `Pending`"* and marking the attempt `Processing`. | Needs alignment so `CheckIn.ProcessingStatus` is the single authoritative state machine, while `PredictionAttempt` (if adopted) tracks per-attempt outcomes. |
| **C-09** | **C# numeric type mismatch (`decimal` vs. `double`)** | `BACKEND_IMPLEMENTATION_GUIDE.md` §4.2 & §5.4 type `BurnRateScore`, `ShapValue`, `MentalFatigueScore`, and `IRiskClassifier.Classify` as `decimal`. However, §10.1 step 8 checks `!double.IsNaN && !double.IsInfinity` (methods that exist on `double`, not `decimal`), and §11.2 lists `double`/`decimal`. | Attempting to deserialize JSON `NaN`/`Infinity` directly into `decimal` throws `JsonException`, and `decimal` lacks `IsNaN`/`IsInfinity`. Needs deliberate wire-vs-storage numeric type design. |
| **C-10** | **Missing `ARCHITECTURE_BLUEPRINT.md` implementation gate** | `DATABASE_DESIGN_DRAFT_v0.1.md` (Status, §7.8), `API_CONTRACTS_DRAFT_v0.1.md` (Status, §1, §11), and `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` (footer) require reviewing `ARCHITECTURE_BLUEPRINT.md` before coding. That file is not present in `Backend/docs/`; instead, `BACKEND_IMPLEMENTATION_GUIDE.md` (Sources §6, §2–§12) synthesizes Watad's blueprint and introduces explicit improvements over Watad. | Needs formal confirmation that `BACKEND_IMPLEMENTATION_GUIDE.md` supersedes/satisfies the `ARCHITECTURE_BLUEPRINT.md` gate. |

### 2.2 Repeated or Conflicting Requirements
- **Synchronous vs. Background ML Execution**: Marked open across `API_CONTRACTS_DRAFT_v0.1.md` §4 & §10.3, `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §6 & §11.2, and `BACKEND_IMPLEMENTATION_GUIDE.md` §10.1 & §14.2, yet `BACKEND_IMPLEMENTATION_GUIDE.md` §3 and §10.3 only design a synchronous inline flow (no background worker, queue, or outbox infrastructure).
- **`Gender` Required vs. Optional**: `PROJECT_REQUIREMENTS_v0.1.md` §12 and `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §3.2 note `gender` is optional in FastAPI (nullable/omissible), whereas `API_CONTRACTS_DRAFT_v0.1.md` §3 validation and `DATABASE_DESIGN_DRAFT_v0.1.md` §2.2 treat `Gender` as required (`Female`/`Male`), and `BACKEND_IMPLEMENTATION_GUIDE.md` §11.2 types `MlPredictionRequestDto.Gender` as `string?`.
- **`WfhSetupAvailable` Representation**: `API_CONTRACTS_DRAFT_v0.1.md` §3 uses `"Yes"`/`"No"` strings, `DATABASE_DESIGN_DRAFT_v0.1.md` §2.2 uses `Yes / No`, `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §3.3 discusses `bool`-to-`"Yes"`/`"No"` mapping, and `BACKEND_IMPLEMENTATION_GUIDE.md` §4.2 & §4.4 leave `bool` vs. enum open.
- **Retry Eligibility of `Pending` Status**: `BACKEND_IMPLEMENTATION_GUIDE.md` §6.3 states `TryTransitionToProcessingAsync` transitions `Pending` *or* `Failed` → `Processing`, while §10.2 and `PROJECT_REQUIREMENTS_v0.1.md` §6 describe retry specifically for `Failed` Check-ins. If inline sync processing is used, a `Pending` Check-in should normally not remain `Pending` unless a crash occurred; if background processing is used, `Pending` should not be manually retried as a failure.

### 2.3 Missing Technical Details
- **Trend Chart Endpoint / Query Contract**: `PROJECT_REQUIREMENTS_v0.1.md` §10 requires a History trend chart and `DATABASE_DESIGN_DRAFT_v0.1.md` §6 specifies ascending submission-time ordering for it, but `API_CONTRACTS_DRAFT_v0.1.md` and `BACKEND_IMPLEMENTATION_GUIDE.md` §5.1 & §8.1 define no trend endpoint, date-range filter, or point limit (`GET /api/v1/check-ins` is paginated newest-first).
- **`topFactor` Selection Rule**: Both `PROJECT_REQUIREMENTS_v0.1.md` §10 and `API_CONTRACTS_DRAFT_v0.1.md` §4 (`GET /api/v1/check-ins`) require `topFactor`, but no document specifies how it is computed (largest `|shapValue|` vs. largest positive `shapValue` vs. first element returned by FastAPI, tie-breaking, or behavior when `explanation_status != "available"`).
- **Stuck `Processing` State Recovery**: `BUSINESS_RULES_v0.1.md` BR-17 and `BACKEND_IMPLEMENTATION_GUIDE.md` §6.3 & §10.2 return `409 Conflict` if a Check-in is already `Processing`, but no document defines a stale-lock timeout/recovery rule if the API process crashes mid-ML call and leaves a row permanently stuck in `Processing`.
- **Password Reset Mechanism & Password Complexity Policy**: `PROJECT_REQUIREMENTS_v0.1.md` §3 and `API_CONTRACTS_DRAFT_v0.1.md` §2 mention forgot/reset password, and `BACKEND_IMPLEMENTATION_GUIDE.md` §5.1 mentions *"token/OTP"*, but neither Identity password complexity rules nor reset delivery format (short OTP for mobile vs. deep-link token) is specified.
- **Identity Roles Policy**: `BACKEND_IMPLEMENTATION_GUIDE.md` §7.2 calls `AddIdentity<ApplicationUser, IdentityRole>`, while `PROJECT_REQUIREMENTS_v0.1.md` §1 & §14 define a single employee-only scope. No roles are defined or checked anywhere.
- **Risk Threshold Boundary & Rounding Rules**: `PROJECT_REQUIREMENTS_v0.1.md` §7, `BUSINESS_RULES_v0.1.md` BR-14, and `BACKEND_IMPLEMENTATION_GUIDE.md` §7.3 do not specify boundary inclusivity (`<` vs. `<=`) or whether classification uses the raw score or a rounded display score.
- **`/health` Endpoint Contract**: `BACKEND_IMPLEMENTATION_GUIDE.md` §8.2 recommends `app.MapHealthChecks("/health")`, which is absent from `API_CONTRACTS_DRAFT_v0.1.md`; it is unspecified whether `/health` checks SQL Server only or also FastAPI `/health`.

### 2.4 Unclear or Ambiguous Requirements
- **`GET /api/v1/work-profile` Before Profile Creation**: `API_CONTRACTS_DRAFT_v0.1.md` §3 shows `"isComplete": true` in the example response, leaving unclear whether a new user without a `WorkProfile` row receives `404 Not Found` or `200 OK` with null fields and `"isComplete": false`.
- **Dashboard Empty State & Estimate Date**: `PROJECT_REQUIREMENTS_v0.1.md` §9 and `API_CONTRACTS_DRAFT_v0.1.md` §5 do not specify the exact JSON shape when a user has 0 check-ins or 0 completed predictions, whether the displayed date is `submittedAtUtc` or `predictedAtUtc`, or whether the backend computes delta values (`scoreChange`) vs. Flutter computing them from `latestPrediction` and `previousPrediction`.
- **`Next Check-in` & Timezone Semantics**: `PROJECT_REQUIREMENTS_v0.1.md` §9, `BUSINESS_RULES_v0.1.md` §C.6, and `API_CONTRACTS_DRAFT_v0.1.md` §5 leave cadence (e.g., 7 days from `latestCheckIn` vs. fixed weekly day) and user timezone handling undefined.
- **Explanation Display & Waterfall Chart**: `PROJECT_REQUIREMENTS_v0.1.md` §8 notes the current API response lacks `base_value` and leaves waterfall chart, all-6 vs. top-3, and exact user-facing labels TBD.
- **`Idempotency-Key` Behavior**: `BUSINESS_RULES_v0.1.md` §C.10, `API_CONTRACTS_DRAFT_v0.1.md` §4, and `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §7 suggest an optional idempotency key without specifying header name, storage table, TTL, or replay semantics.
- **`Delete My Data` vs. `DeleteBehavior.Restrict`**: `BACKEND_IMPLEMENTATION_GUIDE.md` §7.1 specifies `DeleteBehavior.Restrict` on `ApplicationUser → CheckIn` (to protect against accidental cascade deletes), which must be reconciled with explicit deletion or soft-delete rules when `DELETE /api/v1/privacy/my-data` is designed (`API_CONTRACTS_DRAFT_v0.1.md` §7; `DATABASE_DESIGN_DRAFT_v0.1.md` §2.3, §7.5).

### 2.5 Unresolved Database Design Decisions
Per `DATABASE_DESIGN_DRAFT_v0.1.md` §2, §7 and `BACKEND_IMPLEMENTATION_GUIDE.md` §4.3, §7.1, §14.2:
1. `CheckInProfileSnapshot`: separate 1:1 table vs. columns embedded on `CheckIn` (plus confirming `WorkHoursPerDay` inclusion).
2. `Prediction`: single latest successful prediction per `CheckIn` (unique `CheckInId`) vs. retaining multiple predictions (`AttemptNumber` + `IsLatest`).
3. `PredictionAttempt`: dedicated audit table vs. retry counters (`AttemptCount`, `LastProcessingAttemptAtUtc`, `LastErrorCode`) on `CheckIn` only (and `Outcome` in-progress/nullability if table is adopted).
4. `ImputedFeatures`: JSON column on `Prediction` vs. `PredictionImputedFeature` child table.
5. Numeric storage types & precision for `WorkHoursPerDay`, `MentalFatigueScore`, `BurnRateScore`, and `ShapValue`.
6. `WfhSetupAvailable` column type (`bit`/`bool` vs. string/enum) and `Gender` nullability.
7. Consent tracking fields on `ApplicationUser` (timestamp + policy/terms versions).
8. Soft delete vs. hard delete, account deletion semantics, and any dedicated export/audit/idempotency tables.

### 2.6 API Contracts Needing Clarification
Per `API_CONTRACTS_DRAFT_v0.1.md` §2–§10 and `BACKEND_IMPLEMENTATION_GUIDE.md` §8.1, §8.3:
1. Route prefix: `/api/v1/...` vs. Watad's `/api/[controller]/...` (`API_CONTRACTS_DRAFT_v0.1.md` §10.1).
2. Unified response and error envelope (`Result<T>` vs. unwrapped success + §8 error shape).
3. Missing request/response schemas for: `POST /auth/login`, `POST /auth/refresh`, `POST /auth/forgot-password`, `POST /auth/reset-password`, `POST /auth/logout`, `GET /check-ins/{checkInId}`, and `POST /check-ins/{checkInId}/retry`.
4. `POST /check-ins` response status when ML runs in background (`202`) or fails synchronously (`201` vs. `502`/`503`).
5. `GET /check-ins` pagination defaults/max `pageSize`, `status` filter enum casing, and missing Trend Chart endpoint/fields.
6. `GET /work-profile` behavior before initial profile setup (`404` vs. `200` with `isComplete: false`).
7. `GET /dashboard` empty state and change calculation fields.
8. `GET /privacy/data-export` and `DELETE /privacy/my-data` final contracts and status codes.

### 2.7 ML Integration Details Needing Verification
Per `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §2–§11 and `BACKEND_IMPLEMENTATION_GUIDE.md` §11:
1. Live verification against FastAPI source code and `/openapi.json` (all 12 checklist items in `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §10).
2. Exact strings returned in `explanations[].feature`, `imputed_features[]`, `explanation_status`, and `direction`, plus sorting order and null vs. empty-list behavior when SHAP is unavailable.
3. Exact `gender` omission vs. explicit `null` handling and `extra="forbid"` verification.
4. `GET /health` response payload and HTTP status codes.
5. Error payload schemas for `401`, `422`, `500`, and `503`.
6. Handling of technically valid finite predictions outside `[0, 1]`.
7. Outbound `TimeoutSeconds`, retry limits/backoff, sync vs. background execution, and correlation header propagation.

---

## 3. Architecture Review

### 3.1 Confirmation of Agreed Watad-Aligned Architecture
The chosen architecture is fixed and appropriate for Mesh 24/7 (`BACKEND_IMPLEMENTATION_GUIDE.md` §2–§8, §12):
- **.NET 8 4-Layer Clean Architecture**: `Mesh247.Domain`, `Mesh247.Application`, `Mesh247.Infrastructure`, `Mesh247.WebApi` (plus `tests/Mesh247.UnitTests` and `tests/Mesh247.IntegrationTests`).
- **Mandatory Patterns Preserved**: Repository Pattern (`IRepository<T>` + specialized repositories), Unit of Work (`IUnitOfWork`), CQRS with MediatR, FluentValidation (`ValidationBehavior<,>`), EF Core 8 with SQL Server, and ASP.NET Core Identity + JWT Bearer.

### 3.2 Fit of Mesh 24/7 Requirements Within This Architecture

| Layer / Pattern | How Mesh 24/7 Fits Cleanly |
|---|---|
| **`Mesh247.Domain`** | Houses `BaseEntity` (`Guid Id`, `DateTime CreatedAtUtc`), `ApplicationUser` (extending `IdentityUser`), `WorkProfile`, `CheckIn`, `CheckInProfileSnapshot`, `Prediction`, `PredictionExplanation`, conditional `PredictionAttempt` / `RefreshToken`, and domain enums (`Gender`, `CompanyType`, `ProcessingStatus`, `RiskLevel`, `ExplanationDirection`, `PredictionAttemptOutcome`). Check-in answers and snapshot fields can use private setters / factory methods so immutability (`BR-06`, `BR-07`) is enforced in the domain itself while allowing controlled status transitions (`Pending` → `Processing` → `Completed`/`Failed`). |
| **`Mesh247.Application`** | Organizes all use cases into vertical CQRS slices (`Authentication`, `WorkProfiles`, `CheckIns`, `Dashboard`, gated `Privacy`) with MediatR requests/handlers and a FluentValidation validator per command/query (`ValidationBehavior<,>`). Separates API DTOs from internal ML wire DTOs (`Dtos/Ml/`). Defines `IUnitOfWork`, `IRepository<T>`, specialized repository interfaces, `IMlPredictionService`, `IRiskClassifier`, `ITokenService`, `IEmailService`, and `ICurrentUserService` without referencing EF Core, HTTP, or MailKit. `LoggingBehavior<,>` enforces sanitized logging (`PROJECT_REQUIREMENTS_v0.1.md` §13). |
| **Repository Pattern & Unit of Work** | Generic `IRepository<T>` handles standard CRUD/queries without exposing `IQueryable<T>` outside Infrastructure. Specialized repositories encapsulate Mesh 24/7's strict rules: user-scoped queries (`Where(x => x.UserId == currentUserId)`), `AsNoTracking()` reads for Dashboard/History/Snapshot capture, `.AsSplitQuery()` for `CheckInDetails`, `GetLatestTwoCompletedByUserIdAsync` (`BR-11`), and atomic `TryTransitionToProcessingAsync` (`BR-17`). `IUnitOfWork` injects repositories via DI and exposes `ExecuteInTransactionAsync(...)` wrapping `Database.CreateExecutionStrategy()` so Transaction 1 (`CheckIn` + `CheckInProfileSnapshot`) commits before the FastAPI call, and Transaction 2 (`Prediction` + `PredictionExplanation` + `Completed`) commits afterward without holding a DB transaction open during HTTP I/O (`DATABASE_DESIGN_DRAFT_v0.1.md` §5). |
| **`Mesh247.Infrastructure`** | Hosts `ApplicationDbContext : IdentityDbContext<ApplicationUser>` with `UseSqlServer(..., EnableRetryOnFailure())` and `IEntityTypeConfiguration<T>` configurations, SQL Server migrations, Repository/UnitOfWork implementations, Identity + `TokenService` (JWT HMAC-SHA256 + optional refresh tokens), `FastApiMlPredictionService` via Typed `HttpClient` (`AddHttpClient<IMlPredictionService, FastApiMlPredictionService>`), `RiskClassifier` reading `IOptions<RiskClassificationOptions>`, and `AddInfrastructureServices(IConfiguration)` with `.ValidateDataAnnotations().ValidateOnStart()`. |
| **`Mesh247.WebApi`** | Thin controllers (`AuthController`, `WorkProfileController`, `CheckInsController`, `DashboardController`, placeholder `PrivacyController`) dispatch commands/queries via MediatR `ISender` with `CancellationToken`. `ClaimsPrincipalExtensions.GetRequiredUserId()` extracts `UserId` solely from JWT claims (`BR-20`). Middleware executes in strict order: `CorrelationIdMiddleware` → `GlobalExceptionMiddleware` (sanitized error responses with `traceId`) → Development-only Swagger → HTTPS → CORS → Authentication → Authorization → Controllers / `/health`. |

### 3.3 Architecture Alignment Items to Confirm Before Coding
1. **Formal Acceptance of `BACKEND_IMPLEMENTATION_GUIDE.md` Upgrades**: Confirm that the guide's deliberate cleanups over Watad (omitting `IQueryable<T>` on `IRepository<T>`, DI-injecting repositories into `UnitOfWork`, keeping EF Core/MailKit/JwtBearer out of `Application`, adding `GlobalExceptionMiddleware`, and gating Swagger to Development) are approved and satisfy the `ARCHITECTURE_BLUEPRINT.md` gate.
2. **Sync Inline vs. Background Execution**: If background processing is selected instead of synchronous inline ML calls, `Infrastructure` will also require a background worker/hosted service (e.g., `BackgroundService` / `Channel<T>` or DB polling) and `POST /api/v1/check-ins` will return `202 Accepted` / `Pending`.
3. **Envelope & `ValidationBehavior` Alignment**: Reconcile `Result<T>` vs. `API_CONTRACTS_DRAFT_v0.1.md` §8 structured `errors` dictionary, and place DB-dependent `WorkProfile` completeness checks inside `SubmitCheckInCommandHandler` (rather than assuming pre-handler DTO validation checks DB state).
4. **Solution Root Placement**: Confirm whether `Mesh247.sln`, `Directory.Packages.props`, and `tests/` sit under `Backend/` (alongside existing `Backend/docs/` and `Backend/src/`) or at repository root.

---

## 4. Database and Business Logic Review

### 4.1 Entities, Relationships & Confirmed Rules
- **`ApplicationUser` (`IdentityUser`)**: `1 — 0..1` `WorkProfile`, `1 — *` `CheckIn`, optional `1 — *` `RefreshToken`. Passwords managed solely by ASP.NET Core Identity (`DATABASE_DESIGN_DRAFT_v0.1.md` §2.1).
- **`WorkProfile`**: Unique `UserId`, editable 5 fields (`Gender`, `CompanyType`, `Designation`, `WorkHoursPerDay`, `WfhSetupAvailable`). `WorkHoursPerDay` is never sent to ML (`BR-03`).
- **`CheckIn`**: Immutable submitted answers (`MentalFatigueScore`, `ResourceAllocation`, `SubmittedAtUtc`), mutable operational processing fields (`ProcessingStatus`, `LastProcessingAttemptAtUtc`, `ProcessingCompletedAtUtc`, `AttemptCount`, `LastErrorCode`). **Confirmed prohibition (`BR-05`)**: No unique constraint on `(UserId, Week)`.
- **`CheckInProfileSnapshot`**: `1 — 1` immutable snapshot captured from a single consistent read of `WorkProfile` at submission (`BR-07`, `BR-18`).
- **`Prediction` & `PredictionExplanation`**: Stores continuous `BurnRateScore`, backend-derived `RiskLevel`, `ModelName`, `ModelVersion`, `ExplanationStatus`, `ModelNote`, `ImputedFeatures`, and ordered child `PredictionExplanation` rows with raw `FeatureName`, `ShapValue`, `Direction`, and `DisplayOrder`.
- **Indexes & Referential Rules (`DATABASE_DESIGN_DRAFT_v0.1.md` §4; `BACKEND_IMPLEMENTATION_GUIDE.md` §7.1)**:
  - Unique index on `WorkProfile.UserId`; composite indexes on `CheckIn(UserId, SubmittedAtUtc DESC)` and `CheckIn(ProcessingStatus, SubmittedAtUtc)`; unique index on `CheckInProfileSnapshot.CheckInId`; index on `Prediction(CheckInId)`; index on `PredictionExplanation(PredictionId, DisplayOrder)`.
  - `DeleteBehavior.Restrict` on `ApplicationUser → CheckIn` to prevent accidental cascade deletion.
  - String enum conversions (`.HasConversion<string>().HasMaxLength(50)`) and SQL check constraints for bounded numbers (`Designation` 0–5, `MentalFatigueScore` 0–10, `ResourceAllocation` 1–10).

### 4.2 Database & Business Logic Decisions Required Before Implementation

| Area | Decision Required | Why It Must Be Decided Explicitly |
|---|---|---|
| **Snapshot Modeling** | Separate `CheckInProfileSnapshot` 1:1 table vs. embedded columns on `CheckIn`; confirm `WorkHoursPerDay` is included in snapshot. | Determines EF Core entities, configurations, and initial migration schema (`DATABASE_DESIGN_DRAFT_v0.1.md` §2.4, §7.1). |
| **Prediction Multiplicity & Retry Audit** | Unique `Prediction.CheckInId` (latest only) vs. multiple `Prediction` rows (`AttemptNumber`, `IsLatest`); `PredictionAttempt` table vs. `CheckIn` counters only; if `PredictionAttempt` is kept, decide `InProgress` / nullable `Outcome`. | Impacts `Prediction` unique index, `ICheckInRepository` / `IPredictionRepository` queries, retry logic, and initial migration (`DATABASE_DESIGN_DRAFT_v0.1.md` §2.5, §2.8, §7.2–3). |
| **Imputed Features Storage** | JSON string column on `Prediction` vs. `PredictionImputedFeature` child table. | Affects table count, queryability, and migration (`DATABASE_DESIGN_DRAFT_v0.1.md` §2.7). |
| **Numeric Precision & Types** | Exact SQL/C# types and decimal precision for `WorkHoursPerDay`, `MentalFatigueScore`, `BurnRateScore`, and `ShapValue`; `WfhSetupAvailable` (`bool` vs. enum/string); `Gender` nullability. | Prevents C# `decimal`/`double` mismatch (`C-09`), rounding bugs, and migration churn (`DATABASE_DESIGN_DRAFT_v0.1.md` §7.4). |
| **Profile Completeness Rule** | Which fields on `WorkProfile` must be non-null/complete before Check-in is allowed (`CompanyType`, `WfhSetupAvailable`, `Designation` vs. all 5 fields). | Determines `SubmitCheckInCommandHandler` validation and `isComplete` flag on `GET /api/v1/work-profile` (`PROJECT_REQUIREMENTS_v0.1.md` §4). |
| **Work Profile Validation** | Allowed min/max range, step/decimal precision, and units for `WorkHoursPerDay`; user-facing labels for `Designation` `0–5`. | Required for `UpsertWorkProfileCommandValidator` and SQL precision (`BUSINESS_RULES_v0.1.md` §C.1–2). |
| **Processing & Retry Workflow** | Sync inline vs. background execution; manual vs. automatic retry; max retry limit & backoff; whether `Pending` is manually retryable; stale `Processing` lock timeout; permanent `422` handling. | Defines `SubmitCheckInCommand`, `RetryCheckInPredictionCommand`, `TryTransitionToProcessingAsync`, and HTTP response codes (`PROJECT_REQUIREMENTS_v0.1.md` §6; `BUSINESS_RULES_v0.1.md` §C.5). |
| **Risk Classification & Explanations** | Exact `Low`/`Moderate`/`High` thresholds, boundary operators (`<` vs. `<=`), rounding-before-vs-after classification; `topFactor` formula; all-6 vs. top-3 explanations; user-friendly labels; waterfall chart requirement. | Required before implementing `IRiskClassifier` and Check-in/History DTO projections (`BUSINESS_RULES_v0.1.md` §C.3–4). |
| **Dashboard & History Semantics** | `Next Check-in` cadence & timezone rule; `previousPrediction` delta calculation; `submittedAtUtc` vs. `predictedAtUtc`; Trend Chart endpoint/bounds. | Required before implementing `GetDashboardQuery` and History endpoints (`PROJECT_REQUIREMENTS_v0.1.md` §9–10; `BUSINESS_RULES_v0.1.md` §C.6). |
| **Idempotency & Concurrency** | Whether `POST /api/v1/check-ins` supports `Idempotency-Key` header (and storage table/TTL/scope). | Affects schema, handler logic, and Flutter double-tap protection (`BUSINESS_RULES_v0.1.md` §C.10). |
| **Auth & Privacy Policies** | Terms/privacy version & timestamp storage; email verification, reset provider/OTP vs. token, lockout, refresh tokens; soft vs. hard delete; `Export` format/scope; `Delete My Data` scope (reconciling `DeleteBehavior.Restrict`). | Required before implementing Auth production flows and Privacy endpoints (`BUSINESS_RULES_v0.1.md` §C.7–9; `API_CONTRACTS_DRAFT_v0.1.md` §7). |

---

## 5. ML Integration Review

Overall assessment: The logical integration boundary and security model are clearly defined, **but the FastAPI contract is currently documented from handover notes only and has not been verified against the live FastAPI codebase or `/openapi.json`** (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` header, §10).

### 5.1 Request and Response Fields
- **Confirmed Intent**: `POST /predict` accepts 6 exact snake_case fields (`gender`, `company_type`, `wfh_setup_available`, `designation`, `resource_allocation`, `mental_fatigue_score`), rejects unknown fields (`extra="forbid"`), and must never receive `work_hours_per_day` or employee identifiers. `resource_allocation` and `mental_fatigue_score` keys must always be serialized even if null. Response includes `prediction`, `model_name`, `model_version`, `explanation_status`, `explanations[]` (`feature`, `shap_value`, `direction`), `imputed_features[]`, and `note`.
- **Must Confirm Against FastAPI Source / `/openapi.json`**:
  - Exact JSON Schema for `POST /predict` and `GET /health` (types, constraints, nullable rules).
  - Whether `gender` when omitted/null is serialized as `"gender": null` or omitted.
  - Exact strings emitted for `explanations[].feature` and `imputed_features[]` (e.g., `"Mental Fatigue Score"` vs. snake_case), exact enum strings for `explanation_status` (e.g., `"available"` vs. unavailable variants) and `direction`.
  - Whether `explanations` is `[]` or `null` when `explanation_status` is unavailable, and whether `explanations` is pre-sorted.
  - Exact error JSON shapes for `401`, `422`, `500`, and `503`.

### 5.2 Authentication Between Services
- **Confirmed Intent**: Server-to-server `X-API-Key` header from backend config/secret store (`API_KEY` env var); `GET /health` public; `POST /predict` requires valid `X-API-Key`; HTTPS in deployed environments; key never sent to Flutter or logged (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §2, §8).
- **Needs Confirmation**:
  - Whether FastAPI accepts/logs a correlation header (e.g., `X-Correlation-Id`) to support cross-service tracing (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §8).
  - API key rotation and network isolation/firewall expectations in deployment.

### 5.3 Error Handling
- **Confirmed Intent**: Handle HTTP `401` (config/auth defect), `422` (contract mismatch), `500`, `503`, timeouts, DNS/network errors, malformed JSON, and non-finite (`NaN`/`Infinity`) scores without discarding the `CheckIn` or exposing secrets/stack traces to Flutter (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §5; `BACKEND_IMPLEMENTATION_GUIDE.md` §11.3).
- **Needs Confirmation**:
  - Handling of technically valid finite predictions outside `[0, 1]` (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §10, §11.4 — clamp, reject as failed, or accept as-is?).
  - Exact HTTP response returned to Flutter when ML fails on `POST /api/v1/check-ins` (`201`/`202` vs. `502`/`503`).
  - Canonical sanitized `LastErrorCode` taxonomy agreed with Flutter.

### 5.4 Timeouts and Retries
- **Confirmed Intent**: Apply explicit HTTP timeout; never keep DB transaction open during HTTP call; retries reuse the existing `CheckIn` and original `CheckInProfileSnapshot`; never auto-retry permanent `422` errors (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §6–§8).
- **Needs Confirmation**:
  - Exact `TimeoutSeconds` value (`BACKEND_IMPLEMENTATION_GUIDE.md` §11.1 recommends 15–30s as non-binding).
  - Sync inline vs. background execution (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §11.2).
  - Manual-only vs. automatic retry, max attempts, backoff schedule, and ensuring transient HTTP retries (if any) align cleanly with `PredictionAttempt` tracking.
  - Stale `Processing` lock timeout if a worker/request crashes mid-call.

### 5.5 Prediction Persistence
- **Confirmed Intent**: Persist `BurnRateScore`, derived `RiskLevel`, `ModelName`, `ModelVersion`, `ExplanationStatus`, `PredictionExplanation` rows, `ImputedFeatures`, and `ModelNote` in Transaction 2 after `POST /predict` succeeds; still persist a valid prediction when `explanation_status` is unavailable (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §4.2, §6).
- **Needs Confirmation**:
  - Latest prediction only vs. multi-row `Prediction` history (`DATABASE_DESIGN_DRAFT_v0.1.md` §2.5).
  - `ImputedFeatures` storage (JSON column vs. child table) and `PredictionAttempt` table vs. `CheckIn` counters.
  - Numeric wire deserialization (`double` to validate `IsFinite`) vs. storage precision (`decimal` vs. `double` / SQL `float` vs. `decimal(p,s)`).

### 5.6 SHAP Explanations
- **Confirmed Intent**: Only the 6 supported model features are valid explanations (`WorkHoursPerDay` excluded); signed values in Burn Rate units; non-causal disclaimer preserved; store raw `FeatureName` in DB and map display labels in presentation (`DATABASE_DESIGN_DRAFT_v0.1.md` §2.6; `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §4.2).
- **Needs Confirmation**:
  - All 6 factors vs. top 3 shown to Flutter (`PROJECT_REQUIREMENTS_v0.1.md` §8).
  - Exact `topFactor` rule for History list items.
  - Exact user-friendly label mapping dictionary for the 6 raw feature names.
  - Waterfall chart feasibility/removal (`base_value` is not returned by FastAPI).

### 5.7 Model Versioning
- **Confirmed Intent**: Persist `model_name` and `model_version` on `Prediction` (and optionally `PredictionAttempt`) (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §4.2).
- **Needs Confirmation**:
  - Whether historical `Prediction` records and stored `RiskLevel` values remain strictly immutable when `model_version` or `RiskClassification` thresholds are updated (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §11.7).
  - Expected behavior when retrying an older `Failed` Check-in after FastAPI deploys a new `model_version`.

---

## 6. Implementation Readiness

### 6.1 Findings Classification

#### A. Blocking Issues (Must Be Resolved Before Coding Starts)
1. **Confirm Architectural Baseline & Solution Root (`C-10`, §3.3)**: Confirm that `BACKEND_IMPLEMENTATION_GUIDE.md` satisfies the missing `ARCHITECTURE_BLUEPRINT.md` gate, approve its deliberate improvements over Watad, and confirm whether `Mesh247.sln` and `tests/` live under `Backend/` alongside `Backend/src/` and `Backend/docs/`.
2. **Finalize Core API Envelope & ML Failure Semantics (`C-03`, `C-04`)**: Decide `/api/v1` vs. `/api/[controller]`, `Result<T>` vs. unwrapped success + §8 ProblemDetails-like error envelope, and the exact HTTP status/payload when ML fails during `POST /api/v1/check-ins` (`201`/`202` returning `checkInId` vs. `502`/`503`).
3. **Decide ML Execution Model (Sync Inline vs. Background Worker)**: Impacts whether `Infrastructure` needs a background queue/hosted service and changes `POST /api/v1/check-ins` contract (`API_CONTRACTS_DRAFT_v0.1.md` §10.3; `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §11.2).
4. **Finalize Core Database Schema Choices (§2.5, §4.2)**:
   - `CheckInProfileSnapshot` separate 1:1 table vs. embedded columns on `CheckIn` (and confirm `WorkHoursPerDay` inclusion, resolving `C-07`).
   - Single `Prediction` per `CheckIn` vs. multi-row `Prediction` history.
   - `PredictionAttempt` table vs. `CheckIn` counters (and `InProgress`/nullable `Outcome` if adopted, resolving `C-06`).
   - `ImputedFeatures` JSON column vs. child table.
   - Exact C#/SQL numeric types & precisions (`BurnRateScore`, `ShapValue`, `WorkHoursPerDay`, `MentalFatigueScore`, resolving `C-09`), `WfhSetupAvailable` storage type, and `Gender` nullability.
5. **Verify Live FastAPI Contract Against `/openapi.json` (§2.7, §5.1)**: Execute the 12-item checklist in `ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §10 against actual FastAPI source/OpenAPI (exact field names, `extra="forbid"`, null numeric keys, `explanation_status` / `direction` / `feature` strings, `/health` schema, error payloads).
6. **Confirm Work Profile Prerequisite for Check-in (`C-01`)**: Clarify required ML fields vs. full 5-field completeness before Check-in and `GET /api/v1/work-profile` behavior when no profile exists yet.

#### B. Important Decisions (Resolve Before Implementing the Relevant Feature)
1. **Authentication Feature**: Email verification requirement, password reset email provider + OTP vs. link token, password complexity policy, lockout threshold/duration, refresh token & logout revocation support, terms/privacy version + timestamp columns, and exact request/response DTOs for all Auth endpoints.
2. **Work Profile Feature**: Allowed range, decimal precision, and unit rules for `WorkHoursPerDay`; user-facing labels for `Designation` `0–5`.
3. **Check-in, ML Client & Retry Feature**: Outbound `TimeoutSeconds`, out-of-range `[0, 1]` prediction handling, retry policy (manual vs. auto, max attempts, backoff, `Pending` retryability, `422` handling, stale `Processing` lock timeout), `Idempotency-Key` support, and exact DTOs for `GET /check-ins/{id}` and `POST /check-ins/{id}/retry`.
4. **Risk Classification & Explanations Feature**: Approved `Low`/`Moderate`/`High` thresholds, boundary inclusivity and rounding rules, `topFactor` formula, all-6 vs. top-3 display, feature label mapping, and waterfall chart (`base_value`) decision.
5. **Dashboard & History Feature**: Trend chart endpoint/contract, `previousPrediction` delta calculation, `submittedAtUtc` vs. `predictedAtUtc`, `Next Check-in` cadence/timezone rule, pagination defaults/max cap, and empty-state DTOs.
6. **Privacy & Data Actions Feature**: Export format (`JSON`/`CSV`) & included records; Delete My Data scope (data-only vs. full account), soft vs. hard delete (reconciling `DeleteBehavior.Restrict`), re-auth/confirmation, immediate vs. async deletion, and log/backup retention. *(Keep `PrivacyController` unimplemented/placeholder until approved.)*
7. **Model Versioning Policy**: Immutability of historical `Prediction` and `RiskLevel` values across `model_version` and threshold changes.

#### C. Non-Blocking Improvements (Can Be Handled Later)
1. Rate limiting (`429 Too Many Requests`) policy and endpoint rules.
2. Forwarding `X-Correlation-Id` to FastAPI for cross-service log correlation.
3. Production API key rotation and Key Vault / secret-manager integration.
4. Enriching `/health` with SQL Server / FastAPI readiness checks without leaking secrets or internal URLs.
5. Adding a standalone `/predictions` endpoint/module only if later requested by Flutter.
6. `Directory.Packages.props`, `.editorconfig`, and CI automation for tests/migrations.
7. Documenting dataset provenance and model caveats (`ML_INTEGRATION_CONTRACT_DRAFT_v0.1.md` §9) prior to release.

---

### 6.2 Recommended Implementation Sequence

1. **Phase 0 — Pre-Coding Sign-Off Gate**  
   Resolve **Blocking Issues #1–#6**, including verifying FastAPI `/openapi.json` and locking the API envelope and initial DB schema decisions.
2. **Phase 1 — Solution Initialization**  
   Initialize `Mesh247.sln` with `Mesh247.Domain`, `Mesh247.Application`, `Mesh247.Infrastructure`, `Mesh247.WebApi`, `Mesh247.UnitTests`, and `Mesh247.IntegrationTests`; configure inward Clean Architecture project references and package separation (no EF Core/HTTP/MailKit in `Domain` or `Application`).
3. **Phase 2 — Domain Layer (`Mesh247.Domain`)**  
   Implement `BaseEntity`, `ApplicationUser`, `WorkProfile`, `CheckIn` (encapsulating immutable answers and controlled status transitions), `CheckInProfileSnapshot`, `Prediction`, `PredictionExplanation`, conditional `PredictionAttempt` / `RefreshToken`, and all domain enums.
4. **Phase 3 — Persistence, EF Core & Initial Migration (`Mesh247.Infrastructure`)**  
   Implement `ApplicationDbContext : IdentityDbContext<ApplicationUser>`, `IEntityTypeConfiguration<T>` classes (indexes, numeric precision, SQL check constraints, string enum conversions, `DeleteBehavior.Restrict` on `ApplicationUser → CheckIn`), and create/verify the initial SQL Server migration.
5. **Phase 4 — Repository Pattern & Unit of Work (`Application/Interfaces` & `Infrastructure/Persistence`)**  
   Implement `IRepository<T>` / `Repository<T>` (without exposing `IQueryable<T>`), specialized repositories (`IWorkProfileRepository`, `ICheckInRepository` with atomic `TryTransitionToProcessingAsync`, `IPredictionRepository`, etc.), and DI-injected `UnitOfWork` with `ExecuteInTransactionAsync` (`CreateExecutionStrategy()`).
6. **Phase 5 — Application Core Pipeline (`Mesh247.Application`)**  
   Implement `Result<T>` / `PagedResult<T>` matching the approved envelope, MediatR `ValidationBehavior<,>`, secret-safe `LoggingBehavior<,>`, Options classes with `ValidateDataAnnotations().ValidateOnStart()`, and `AddApplicationServices()`.
7. **Phase 6 — Authentication & Identity/JWT** *(Gated on Auth Important Decisions)*  
   Configure ASP.NET Core Identity, JWT Bearer validation (`ClockSkew = TimeSpan.Zero`), `TokenService`, `ClaimsPrincipalExtensions.GetRequiredUserId()`, Authentication CQRS commands/validators, and `AuthController`.
8. **Phase 7 — Work Profile Slice** *(Gated on Work Profile Important Decisions)*  
   Implement `GetWorkProfileQuery`, `UpsertWorkProfileCommand`, validators, and `WorkProfileController`.
9. **Phase 8 — ML Client & Risk Classifier** *(Gated on ML & Risk Important Decisions)*  
   Implement `FastApiMlPredictionService` Typed `HttpClient` (strict snake_case `[JsonPropertyName]`, non-omitted numeric keys, `X-API-Key`, explicit timeout, sanitized error codes), `RiskClassifier`, and serialization/contract unit tests.
10. **Phase 9 — Check-in, Snapshot, Prediction & Retry Workflow** *(Gated on Check-in/Retry Important Decisions)*  
    Implement `SubmitCheckInCommand` (Tx 1 → close Tx → ML call → Tx 2 or failure retention), `RetryCheckInPredictionCommand` (using existing `CheckInId` + `CheckInProfileSnapshot` + `409` concurrency guard), `GetCheckInHistoryQuery`, `GetCheckInDetailsQuery`, validators, and `CheckInsController`.
11. **Phase 10 — Home Dashboard & History Trend** *(Gated on Dashboard/History Important Decisions)*  
    Implement `GetDashboardQuery` (`latestCheckIn` vs. `latestPrediction` isolation), trend query/endpoint (if approved), and `DashboardController`.
12. **Phase 11 — WebApi Hardening & Cross-Cutting Middleware**  
    Wire `CorrelationIdMiddleware`, `GlobalExceptionMiddleware`, CORS, Development-only Swagger with Bearer JWT auth, and `/health`.
13. **Phase 12 — Privacy & Data Actions** *(Strictly gated on Privacy Important Decisions)*  
    Implement `ExportMyDataQuery`, `DeleteMyDataCommand`, and `PrivacyController`.
14. **Phase 13 — Automated Verification Suite**  
    Build unit tests (validators, `RiskClassifier`, ML JSON serialization invariants, handlers) and integration tests (`WebApplicationFactory` covering cross-user `404` isolation, Check-in & snapshot immutability after profile edits, ML failure retention + snapshot-preserving retry, concurrent retry `409` conflict, and Dashboard `latestPrediction` integrity).
