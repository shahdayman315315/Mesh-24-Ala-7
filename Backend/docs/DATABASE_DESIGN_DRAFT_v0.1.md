# Mesh 24/7 — Proposed Database Design
**Version:** 0.1 — Draft for architecture review  
**Status:** Conceptual model only. Final table structure must be aligned with the extracted legacy Architecture Blueprint and selected Identity implementation.

## 1. Design Goals

The database must support:
- User accounts and private user-owned data.
- Editable current Work Profile.
- Immutable Check-in records.
- A Work Profile snapshot per Check-in.
- Prediction processing and retry.
- Stored prediction result and SHAP explanations.
- Historical trends and dashboard queries.
- Data export and deletion.

Avoid storing duplicated data without a clear historical or operational reason. The profile snapshot is intentional duplication because historical predictions must remain interpretable after profile edits.

## 2. Proposed Entities

### 2.1 Application User
Use the user entity supported by the chosen authentication architecture (for example, an Identity user extension if the legacy project uses ASP.NET Core Identity).

Potential application-specific fields:
- Id
- FullName
- Email (managed by Identity/authentication framework)
- CreatedAtUtc
- UpdatedAtUtc (optional)

Do not create a separate password table or store password hashes manually if Identity is used.

### 2.2 WorkProfile
One current profile per user.

Suggested fields:
- Id
- UserId (unique FK)
- Gender (Female / Male)
- CompanyType (Product / Service)
- Designation (0–5)
- WorkHoursPerDay (numeric; exact precision/range TBD)
- WfhSetupAvailable (`bool`; mapped explicitly to `"Yes"` / `"No"` in ML requests)
- CreatedAtUtc
- UpdatedAtUtc

Relationship:
- ApplicationUser 1 — 0..1 WorkProfile

### 2.3 CheckIn
One row per submitted Check-in.

Suggested fields:
- Id
- UserId (FK)
- SubmittedAtUtc
- MentalFatigueScore (`double`, 0–10)
- ResourceAllocation (integer 1–10)
- ProcessingStatus (Pending / Processing / Completed / Failed)
- LastProcessingAttemptAtUtc (nullable)
- ProcessingCompletedAtUtc (nullable)
- AttemptCount (default 0)
- LastErrorCode (nullable, sanitized)
- CreatedAtUtc

*(Approved for MVP: attempt tracking metadata is stored directly on `CheckIn`; no separate `PredictionAttempt` table is created.)*

Rules:
- No unique constraint on UserId + week; multiple submissions per week are allowed.
- No normal Update endpoint for answers.
- Do not cascade-delete historical records accidentally unless that behavior is explicitly approved.

### 2.4 CheckInProfileSnapshot
A one-to-one immutable snapshot associated with a CheckIn.

Suggested fields:
- Id
- CheckInId (unique FK)
- Gender
- CompanyType
- Designation
- WorkHoursPerDay (stored for historical reference; never sent to the ML model)
- WfhSetupAvailable (`bool`; mapped explicitly to `"Yes"` / `"No"` in ML requests)
- CapturedAtUtc

**Approved Decision:** `CheckInProfileSnapshot` is modeled as a separate one-to-one entity with `CheckIn` and includes `WorkHoursPerDay` (never sent to FastAPI).

### 2.5 Prediction
A successfully returned model prediction.

Suggested fields:
- Id
- CheckInId (unique FK — at most one successful Prediction per Check-in)
- BurnRateScore (`double`, validated with `double.IsFinite`)
- RiskLevel (Low / Moderate / High; derived by backend)
- ModelName
- ModelVersion
- ExplanationStatus
- ImputedFeaturesJson (JSON string stored inside `Prediction`)
- ModelNote (nullable)
- CreatedAtUtc

**Approved Decision:** One `CheckIn` has at most one successful `Prediction` (`CheckInId` is unique), and `ImputedFeatures` is stored as JSON inside `Prediction`.

### 2.6 PredictionExplanation
One explanation row per feature returned by SHAP.

Suggested fields:
- Id
- PredictionId (FK)
- FeatureName
- ShapValue (`double`, validated with `double.IsFinite`)
- Direction (increases_prediction / decreases_prediction / no_effect)
- DisplayOrder

Relationship:
- Prediction 1 — many PredictionExplanation

Store the model's feature name exactly as received, and map to user-facing labels in the presentation/API layer rather than corrupting the source feature identifier.

### 2.7 PredictionImputedFeature (Not Created — Approved Decision)
The API may return a list of imputed feature names.

**Approved Decision:** Store `ImputedFeatures` as a JSON string column inside `Prediction`. Do not create a separate child table.

### 2.8 PredictionAttempt (Not Created for MVP — Approved Decision)
**Approved Decision:** Do not create a `PredictionAttempt` table. Store attempt metadata (`AttemptCount`, `LastProcessingAttemptAtUtc`, `ProcessingCompletedAtUtc`, `LastErrorCode`) directly on `CheckIn`.

## 3. Relationships Overview

```mermaid
erDiagram
    APPLICATION_USER ||--o| WORK_PROFILE : owns
    APPLICATION_USER ||--o{ CHECK_IN : submits
    CHECK_IN ||--|| CHECK_IN_PROFILE_SNAPSHOT : captures
    CHECK_IN ||--o| PREDICTION : produces
    PREDICTION ||--o{ PREDICTION_EXPLANATION : explains
```

One Check-in captures one immutable `CheckInProfileSnapshot` and produces at most one successful `Prediction`. Attempt metadata is stored on `CheckIn`.

## 4. Key Constraints & Indexes

Recommended:
- Unique index on WorkProfile.UserId.
- Index on CheckIn(UserId, SubmittedAtUtc DESC).
- Index on CheckIn(ProcessingStatus, SubmittedAtUtc) for operational processing/retry queries.
- Unique index on Prediction(CheckInId).
- Index on PredictionExplanation(PredictionId, DisplayOrder).
- Foreign keys for all ownership and child relationships.
- Appropriate check constraints for numeric ranges where supported.

Do not add a unique per-week Check-in constraint.

## 5. Important Transaction & Processing Flow

1. Read authenticated UserId from claims.
2. Load current WorkProfile.
3. Validate Check-in answers and verify that all required ML-related Work Profile fields are present.
4. In one database transaction, create CheckIn + immutable CheckInProfileSnapshot with status Pending.
5. Commit transaction.
6. Change status to Processing using a safe concurrency strategy.
7. Call FastAPI synchronously (MVP) outside the database transaction.
8. On success, persist Prediction + explanation/imputed-feature data and mark CheckIn Completed in a transaction.
9. On failure, persist sanitized failure metadata and mark CheckIn Failed.
10. Retry uses the same CheckInId and existing snapshot; it does not create a new CheckIn or recapture the current profile.

Never keep a database transaction open while waiting for the external ML HTTP request.

## 6. Dashboard Query Semantics

- Latest Check-in: most recent CheckIn by SubmittedAtUtc, regardless of status.
- Latest Prediction: latest successfully completed Prediction belonging to the user.
- Previous Prediction: the completed Prediction immediately preceding the latest completed one.
- Trend chart: completed predictions ordered by their associated CheckIn submission time.
- Failed/Pending Check-ins must not be presented as completed Burn Rate estimates.

## 7. Open Database Decisions

Resolved by approved implementation decisions:
- Separate 1:1 `CheckInProfileSnapshot` entity (including `WorkHoursPerDay`, never sent to ML).
- At most one successful `Prediction` per `CheckIn` (unique `CheckInId`).
- No `PredictionAttempt` table (store attempt metadata on `CheckIn`).
- `ImputedFeatures` stored as JSON inside `Prediction`.
- `WfhSetupAvailable` stored as `bool` (mapped to `"Yes"`/`"No"` in ML requests).
- ML-related numeric values (`MentalFatigueScore`, `BurnRateScore`, `ShapValue`) use `double` and are validated with `double.IsFinite`.

Still open (**TBD**):
1. Exact numeric precision/range for `WorkHoursPerDay`.
2. Soft delete vs. hard delete and account deletion behavior.
3. Terms acceptance storage.
4. Whether export jobs/audit events require dedicated tables.
5. Exact naming/types for remaining unresolved features.

## 8. Important Implementation Notes

- The current ML service expects `resource_allocation` and `mental_fatigue_score` keys even when null. The current UI appears to require values, but backend serialization must preserve required keys.
- Gender is part of the current profile UI and should be supplied as the selected value.
- Do not send WorkHoursPerDay to FastAPI.
- `CompanyType`, `WfhSetupAvailable`, and `Designation` must be valid non-null model inputs.
- The ML API key must never be stored in the database or returned to Flutter.
