# Employee Burn Rate API

Minimal FastAPI service that serves the **ExtraTreesRegressor** pipeline trained in
`../employee_burn_rate_final.ipynb` and returns local SHAP explanations.
It is meant to be called server-to-server by the existing .NET backend.

## Files

| File | Purpose |
|---|---|
| `main.py` | FastAPI app (loads the model + SHAP explainer once at startup) |
| `requirements.txt` | Pinned dependencies (match the versions used to train/export the model) |
| `burn_rate_model.joblib` | Fitted preprocessing + Extra Trees pipeline, feature order, version, best hyperparameters, SHAP background sample |

The original CSV is **not** needed at runtime.

## Regenerating the model

Run `employee_burn_rate_final.ipynb` top to bottom from the project root. The last cell
(*13. Model Export for the API*) verifies that the final estimator is an
`ExtraTreesRegressor` and writes `ml_api/burn_rate_model.joblib`.
If you upgrade `scikit-learn`, re-export the model with the same version you pin in `requirements.txt`.

## Endpoints

### `GET /health` (no API key)

```json
{ "status": "healthy", "model_loaded": true, "model_name": "ExtraTreesRegressor" }
```

### `POST /predict` (requires `X-API-Key` header)

Request — unknown fields are rejected (`gender` is optional and defaults to `null`):

| Field | Model feature | Allowed values |
|---|---|---|
| `gender` | Gender | `"Female"`, `"Male"`, `null`, or omitted |
| `company_type` | Company Type | `"Product"`, `"Service"` |
| `wfh_setup_available` | WFH Setup Available | `"No"`, `"Yes"` |
| `designation` | Designation | integer `0`–`5` (as encoded in the dataset) |
| `resource_allocation` | Resource Allocation | whole number `1`–`10`, or `null` |
| `mental_fatigue_score` | Mental Fatigue Score | number `0`–`10`, or `null` |

Missing `gender` is imputed with the training most-frequent category by the fitted categorical imputer.
Missing `resource_allocation` or `mental_fatigue_score` values are imputed with the training median by the
fitted numeric imputer. Any imputed features are listed in `imputed_features` in the response.

```bash
curl -X POST https://<your-service>.onrender.com/predict \
  -H "Content-Type: application/json" -H "X-API-Key: $API_KEY" \
  -d '{"gender":"Male","company_type":"Service","wfh_setup_available":"No",
       "designation":1,"resource_allocation":4,"mental_fatigue_score":7.6}'
```

Response (illustrative values):

```json
{
  "prediction": 0.56,
  "model_name": "ExtraTreesRegressor",
  "model_version": "1.0",
  "explanation_status": "available",
  "explanations": [
    { "feature": "Mental Fatigue Score", "shap_value": 0.14, "direction": "increases_prediction" },
    { "feature": "Designation", "shap_value": -0.02, "direction": "decreases_prediction" }
  ],
  "imputed_features": [],
  "note": "SHAP values explain model predictions and do not establish causality."
}
```

- `explanations` contains every original feature, sorted by absolute SHAP value. Transformed columns
  (one-hot and missing indicators, if present) are summed back into their original feature. Values are signed
  and in Burn Rate units.
- If SHAP fails to initialize or fails for a request, the prediction is still returned with
  `explanation_status: "unavailable"` and an empty list.
- Status codes: `401` bad/missing key, `422` invalid input, `503` `API_KEY` not configured on the server.

## Run locally

```bash
cd ml_api
pip install -r requirements.txt
# PowerShell: $env:API_KEY="dev-key"   |   bash: export API_KEY=dev-key
uvicorn main:app --host 0.0.0.0 --port 8000
```

Interactive docs: http://localhost:8000/docs

## Deploy on Render (Python Web Service)

| Setting | Value |
|---|---|
| Root Directory | `ml_api` |
| Runtime | Python 3 |
| Build Command | `pip install -r requirements.txt` |
| Start Command | `uvicorn main:app --host 0.0.0.0 --port $PORT` |
| Health Check Path | `/health` |

Environment variables:

| Name | Value |
|---|---|
| `API_KEY` | A long random secret (e.g. `python -c "import secrets; print(secrets.token_urlsafe(32))"`) |
| `PYTHON_VERSION` | `3.13.5` (the version used to train/export the model) |

Make sure `burn_rate_model.joblib` is committed to the repository (it must not be git-ignored),
otherwise the service fails at startup.

## Calling from .NET

Store the same key in the backend's configuration (e.g. environment variable) and send it on every request:

```csharp
client.DefaultRequestHeaders.Add("X-API-Key", configuration["BurnRateApi:ApiKey"]);
var response = await client.PostAsJsonAsync("/predict", request);
```

Use snake_case JSON property names (e.g. `[JsonPropertyName("mental_fatigue_score")]`).
Render free instances sleep when idle, so allow a generous timeout for the first request.
