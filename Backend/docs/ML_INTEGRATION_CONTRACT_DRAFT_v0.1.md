# Mesh 24/7 — ML Integration Contract

**Version:** 0.1  
**Status:** Draft — based on the ML team's Technical Handover  
**Audience:** ASP.NET Core Backend, Python ML Service, QA  
**Purpose:** Define the server-to-server contract between the .NET backend and the existing FastAPI prediction service.

> This document records the currently reported ML contract. Before implementation, verify it against the actual FastAPI code and OpenAPI schema. Do not silently change feature names, enum values, or response fields.

---

## 1. Integration Boundary

The Flutter application communicates only with the ASP.NET Core backend.

```text
Flutter App
    |
    | HTTPS + user authentication
    v
ASP.NET Core Backend
    |
    | HTTP(S) + X-API-Key
    v
Python FastAPI ML Service
    |
    v
ExtraTreesRegressor + SHAP
```

Responsibilities:

- **Flutter:** collect user input and display backend results. It must never call the ML service directly.
- **ASP.NET Core:** authenticate the employee, validate ownership and business rules, persist the Check-in and profile snapshot, call the ML service, classify the returned score into a risk level, and persist the result.
- **FastAPI:** validate the model input, run the regression pipeline, and return the continuous prediction with optional SHAP explanations.

The ML API key must remain on the backend and must never be included in Flutter configuration, application responses, or client logs.

## 2. Service Configuration

| Setting | Current reported value |
|---|---|
| Local base URL | `http://localhost:8000` |
| Health endpoint | `GET /health` |
| Prediction endpoint | `POST /predict` |
| Authentication header | `X-API-Key` |
| API key setting | `API_KEY` environment variable |
| API documentation | `/docs`, `/redoc`, `/openapi.json` |

Deployment must use HTTPS. The base URL and API key must be supplied through environment-specific configuration or a secret store, not hard-coded.

`GET /health` is reported as public. `POST /predict` requires a valid `X-API-Key`.

## 3. Prediction Request

### 3.1 Exact reported JSON contract

```json
{
  "gender": "Female",
  "company_type": "Product",
  "wfh_setup_available": "Yes",
  "designation": 2,
  "resource_allocation": 6,
  "mental_fatigue_score": 7.5
}
```

### 3.2 Field mapping

| JSON field | Source in Mesh 24/7 | Type | Required behavior |
|---|---|---|---|
| `gender` | Work Profile | string or null | Optional in ML API; send the user's selected value |
| `company_type` | Work Profile | string | Required: `Product` or `Service` |
| `wfh_setup_available` | Work Profile | string | Required: `Yes` or `No` |
| `designation` | Work Profile | integer | Required: 0–5 |
| `resource_allocation` | Check-in | integer or null | Key must be present; valid whole number 1–10 or null |
| `mental_fatigue_score` | Check-in | number or null | Key must be present; valid number 0–10 or null |

Important:

- Preserve the exact snake_case JSON field names.
- Enum strings are case-sensitive according to the current handover.
- `WorkHoursPerDay` is stored in the user's profile and Check-in snapshot, but is **not** an ML feature. Do not send it.
- Do not send unrelated dataset fields such as `employee_id`, `sleep_hours`, `work_hours_per_week`, or `date_of_joining`.
- The ML schema reportedly rejects unknown fields (`extra="forbid"`).
- Although the service accepts null for the two numeric fields, the current Check-in UI requires both values. The backend should enforce the UI/business rule unless the product team explicitly changes it.
- The `gender` field is optional in the service, but Mesh 24/7 currently collects it and should send the selected value.

### 3.3 Backend serialization notes

Use explicit JSON property names (for example, .NET `JsonPropertyName`) so C# naming conventions do not alter the wire contract.

The numeric keys `resource_allocation` and `mental_fatigue_score` must remain present even if their values are null. Review any global null-omission serializer setting; configure these properties to serialize explicit nulls if null input is ever allowed.

Work-from-home (`WfhSetupAvailable`) is stored as `bool` in the database and must be mapped explicitly:
- `true` → `"Yes"`
- `false` → `"No"`

Do not rely on `ToString()` for enum or Boolean mapping.

## 4. Prediction Response

### 4.1 Example response

```json
{
  "prediction": 0.5574760455548019,
  "model_name": "ExtraTreesRegressor",
  "model_version": "1.0",
  "explanation_status": "available",
  "explanations": [
    {
      "feature": "Mental Fatigue Score",
      "shap_value": 0.1288163429087399,
      "direction": "increases_prediction"
    },
    {
      "feature": "Designation",
      "shap_value": -0.023517577769353582,
      "direction": "decreases_prediction"
    }
  ],
  "imputed_features": [],
  "note": "SHAP values explain model predictions and do not establish causality."
}
```

The example is abbreviated; the service is reported to return explanations for the six original input features when explanations are available.

### 4.2 Response field handling

| Field | Backend handling |
|---|---|
| `prediction` | Parse as `double`, validate with `double.IsFinite` and within the expected supported range before classifying, and persist as `double` |
| `model_name` | Persist for traceability |
| `model_version` | Persist for traceability |
| `explanation_status` | Store whether explanations are available |
| `explanations` | Persist feature name, signed SHAP value (`double`, validated with `double.IsFinite`), and direction |
| `imputed_features` | Persist as JSON inside `Prediction` |
| `note` | Preserve as explanatory metadata; do not present SHAP as causal evidence |

The service is reported to return a continuous regression score, not a Low/Moderate/High category. Risk classification belongs to the .NET backend and must use centrally configured thresholds.

Do not assume the service always returns SHAP explanations. If `explanation_status` is unavailable, the backend should still preserve a valid prediction and expose an appropriate explanation-unavailable state to the client.

The service's SHAP values are signed contributions in prediction units. A positive value indicates a contribution that increases the model output relative to the explainer baseline; a negative value indicates a contribution that decreases it. They do not prove that a feature causes burnout or employee outcomes.

## 5. Reported HTTP Status Codes

| Status | Reported meaning | Suggested backend behavior |
|---|---|---|
| 200 | Prediction succeeded | Validate and persist response |
| 401 | Missing or incorrect API key | Treat as integration configuration/authentication failure; do not expose secret details to client |
| 422 | Request validation failed | Log sanitized contract details; treat as a backend-to-ML contract defect unless user input mapping is responsible |
| 500 | Prediction failed | Mark attempt failed and allow retry according to retry policy |
| 503 | ML service is not configured | Mark attempt failed; alert/record operational configuration issue |

The backend should also handle network timeout, DNS/connection failure, malformed JSON, unexpected response shape, and non-finite prediction values.

## 6. Persistence and Processing Sequence

Recommended logical sequence for each Check-in:

1. Authenticate the employee and validate the submitted values.
2. Create the immutable Check-in record.
3. Save the Work Profile snapshot associated with that Check-in.
4. Initialize processing status (`Pending`) and attempt tracking fields directly on `CheckIn` (no separate `PredictionAttempt` table in MVP).
5. Build the ML request from the Check-in and its `CheckInProfileSnapshot` (excluding `WorkHoursPerDay`). Never rebuild it from the employee's current profile after submission.
6. Atomically mark `CheckIn` as `Processing` (incrementing `AttemptCount`) and call `POST /predict` synchronously (MVP) outside any open database transaction.
7. On a valid response, validate ML numeric values (`double`) using `double.IsFinite`, persist at most one successful `Prediction` (including `ImputedFeatures` as JSON), `PredictionExplanation` rows, and model metadata.
8. Calculate the risk category using the backend's configured thresholds.
9. Mark `CheckIn.ProcessingStatus` as `Completed`.
10. On failure, preserve the Check-in, record a sanitized `LastErrorCode` and `Failed` status on `CheckIn`, return HTTP `201` (on initial submit) with the Check-in status, and permit retry for that same Check-in without creating a second Check-in.

**Approved MVP Decision:** Synchronous ML processing is used for the MVP.

## 7. Retry and Idempotency

- A retry must target the existing Check-in.
- A retry must use the original saved profile snapshot and Check-in answers.
- A retry must not create a duplicate Check-in.
- Track attempt metadata (`AttemptCount`, `LastProcessingAttemptAtUtc`, `LastErrorCode`) on `CheckIn` (no separate `PredictionAttempt` table in MVP).
- Do not retry permanent contract errors (for example, repeated 422 responses) automatically without correcting the mapping or payload.
- Timeout, retry count, backoff strategy, and manual-versus-automatic retry behavior are still open decisions.
- Consider an idempotency key on the public Check-in submission endpoint to protect against accidental duplicate submissions caused by repeated taps or network retries. This is separate from the intentional rule that an employee may submit multiple Check-ins in a week.

## 8. Security and Logging

- Keep `API_KEY` in backend secret configuration.
- Never return the ML API key or raw upstream authentication response to Flutter.
- Do not log secrets, authorization headers, or unnecessary employee-identifying data.
- Use a correlation identifier to connect a Check-in, prediction attempt, and upstream request.
- Apply an explicit timeout to outbound ML requests.
- Use HTTPS for deployed service-to-service traffic.
- Restrict the ML service network exposure where deployment infrastructure allows it.

## 9. Model and Data Caveats

The handover reports an `ExtraTreesRegressor` pipeline with model version `1.0`, trained on 22,750 rows. It reports CV R² of approximately 0.905 and held-out test R² of approximately 0.903.

These figures are reported by the ML handover and are not independently validated here. The handover also reports that the dataset rows are dated in 2008 and that a random split was used. The team should document dataset provenance, representativeness, split methodology, and limitations before making product or scientific claims.

The score must be described as a model estimate, not a medical diagnosis, clinical burnout assessment, or definitive judgment about an employee.

## 10. Contract Verification Checklist

Before integration is marked complete, the backend and ML teams should jointly verify:

- [ ] Actual `/openapi.json` matches the field names, types, required fields, and enum values in this document.
- [ ] `GET /health` behavior is confirmed.
- [ ] Missing and incorrect API-key behavior is confirmed.
- [ ] Null serialization behavior is tested for both numeric keys.
- [ ] Unknown fields are rejected as expected.
- [ ] The response includes all expected fields and the actual explanation feature names.
- [ ] Behavior when SHAP is unavailable is tested.
- [ ] Out-of-range, NaN, and infinite prediction handling is defined.
- [ ] Timeout and service-unavailable behavior is tested.
- [ ] A retry reuses the original Check-in snapshot.
- [ ] Risk thresholds are configured and documented in the backend.
- [ ] Logs do not contain API keys or sensitive employee information.

## 11. Open Decisions

1. Confirm the contract against the actual FastAPI source and `/openapi.json`.
2. *(Resolved for MVP)* Backend calls ML synchronously.
3. Define request timeout, retry policy, and maximum attempts.
4. Decide how to handle a technically valid prediction outside the expected 0–1 range.
5. Finalize risk thresholds after inspecting model-output distribution and product review.
6. Decide whether the client sees all six explanations or a selected subset.
7. Confirm how model version changes will be recorded and whether historical predictions remain immutable.

---

**Document status:** Draft reference for review. It is not an instruction to begin implementation until the architecture blueprint and the open decisions have been reviewed.
