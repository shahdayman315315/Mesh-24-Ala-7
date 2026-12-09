# Mesh 24/7 — Business Rules
**Version:** 0.1 — Draft baseline  
**Status:** Agreed rules plus explicitly marked open decisions.

## A. Confirmed Rules

### BR-01 — User ownership
Every Work Profile, Check-in, Prediction, and explanation belongs to one authenticated user.

### BR-02 — Profile fields
The Work Profile contains Gender, Company Type, Designation, Work Hours per Day, and WFH Setup.

### BR-03 — Work Hours
Work Hours per Day is stored and shown in the application. It is not an input to the current ML model and must not be sent to FastAPI or represented as a SHAP factor.

### BR-04 — Gender
Gender remains in the Work Profile and is sent to the model using the selected supported value.

### BR-05 — Multiple check-ins
A user may submit multiple Check-ins in the same week. Do not enforce a one-check-in-per-week database uniqueness constraint.

### BR-06 — Immutable submission
After submission, Check-in answers cannot be edited through the application. A new submission creates a new Check-in.

### BR-07 — Profile snapshot
Every Check-in stores a separate one-to-one `CheckInProfileSnapshot` of the Work Profile values (including `WorkHoursPerDay`, which is never sent to the ML model) as they existed at submission time. Later profile edits do not alter historical snapshots. ML-related Work Profile fields are required before allowing Check-in creation.

### BR-08 — Save before prediction
Persist the Check-in and snapshot before making the external ML request.

### BR-09 — Retry same Check-in
If prediction fails, retain the Check-in and allow prediction retry for that same Check-in. Retry must not create a new Check-in.

### BR-10 — Processing status
Track prediction processing status. Proposed values: Pending, Processing, Completed, Failed.

### BR-11 — Latest completed estimate
A pending/failed newer Check-in must not replace the latest successfully completed prediction displayed as the current estimate.

### BR-12 — ML features
Send only the supported model inputs: gender, company_type, wfh_setup_available, designation, resource_allocation, mental_fatigue_score. Preserve exact API field names and values.

### BR-13 — Explanations
The result screen must align with the six features returned by the model. Do not show Work Hours as a model explanation.

### BR-14 — Risk category
The backend derives Low/Moderate/High from the continuous prediction using configurable thresholds. These thresholds are product-defined and require validation before final approval.

### BR-15 — Privacy
Individual results are private to the employee. Do not expose individual predictions to employers or other users.

## B. Proposed Technical Rules (to confirm during design)

### BR-16 — Prediction attempt metadata
Approved for MVP: store attempt metadata (attempt count, last attempt timestamp, sanitized last error code) directly on `CheckIn` rather than creating a separate `PredictionAttempt` table. Each Check-in stores at most one successful `Prediction`. Do not store secrets or sensitive stack traces in user-visible records.

### BR-17 — Concurrency
Prevent two simultaneous retries for the same Check-in from creating conflicting active processing operations. Use an atomic status transition or equivalent concurrency control.

### BR-18 — Snapshot consistency
Create the profile snapshot from a single consistent read of the current profile at Check-in submission time.

### BR-19 — Prediction persistence
Persist the raw numeric prediction, model name/version, explanation status, explanation feature names, SHAP values, directions, imputed feature names, and model note.

### BR-20 — Ownership enforcement
Derive user ownership from the authenticated principal on the server. Never rely solely on a client-provided owner/user ID.

## C. Open Decisions — Do Not Guess

1. Work Hours: allowed range, decimal precision, and unit validation.
2. Designation: user-facing meaning/labels for values 0–5.
3. Risk thresholds: exact Low/Moderate/High boundaries.
4. Explanation display: all six factors or top three; wording; waterfall chart requirement.
5. Retry: manual vs. automatic; retry limit and backoff. *(Attempt retention resolved for MVP: attempt metadata is stored on `CheckIn` and at most one successful `Prediction` is stored per `CheckIn`.)*
6. Next Check-in: fixed cadence or calculated from latest Check-in; timezone behavior.
7. Download My Data: JSON/CSV/PDF and exact included records.
8. Delete My Data: delete only application data or delete account too; confirmation and retention policy.
9. Authentication: email verification, reset-email provider, terms acceptance versioning.
10. Duplicate/in-flight submissions: whether rapid repeated taps should be idempotent or create separate Check-ins. Recommended: protect against accidental double-submit with an idempotency key while still allowing intentional multiple submissions.
11. Null model inputs: UI currently requires fatigue and resource allocation; decide whether nulls are allowed from the application or only handled defensively by the API.
