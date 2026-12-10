"""Employee Burn Rate prediction service.

Serves the ExtraTreesRegressor pipeline trained in `employee_burn_rate_final.ipynb`
together with local SHAP explanations. The model is loaded once at startup; this
service never trains, tunes, or reads the original dataset.
"""

from __future__ import annotations

import logging
import os
import secrets
from contextlib import asynccontextmanager
from dataclasses import dataclass
from pathlib import Path
from typing import Any, AsyncIterator, Literal, get_args

import joblib
import numpy as np
import pandas as pd
import shap
from fastapi import Depends, FastAPI, HTTPException, Request, Security, status
from fastapi.security import APIKeyHeader
from pydantic import BaseModel, ConfigDict, Field, field_validator
from sklearn.ensemble import ExtraTreesRegressor
from sklearn.impute import SimpleImputer
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import OneHotEncoder

MODEL_PATH = Path(__file__).resolve().parent / "burn_rate_model.joblib"
EXPECTED_MODEL_NAME = "ExtraTreesRegressor"
SHAP_NOTE = "SHAP values explain model predictions and do not establish causality."

# API field name -> original training column name (also defines the model's feature order).
FIELD_TO_FEATURE: dict[str, str] = {
    "gender": "Gender",
    "company_type": "Company Type",
    "wfh_setup_available": "WFH Setup Available",
    "designation": "Designation",
    "resource_allocation": "Resource Allocation",
    "mental_fatigue_score": "Mental Fatigue Score",
}

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")
logger = logging.getLogger("burn_rate_api")


# ---------------------------------------------------------------------------
# Schemas
# ---------------------------------------------------------------------------
# Trained categorical values (never include None here; missing Gender is imputed by the pipeline).
GenderCategory = Literal["Female", "Male"]
CompanyType = Literal["Product", "Service"]
WfhSetup = Literal["No", "Yes"]
Designation = Literal[0, 1, 2, 3, 4, 5]


class PredictionRequest(BaseModel):
    """One employee record. Gender is optional; numeric fields may be explicitly null."""

    model_config = ConfigDict(extra="forbid")

    gender: GenderCategory | None = Field(
        default=None,
        description="Optional ('Female' or 'Male'). Null or omitted is imputed with the training most-frequent value.",
    )
    company_type: CompanyType
    wfh_setup_available: WfhSetup
    designation: Designation = Field(description="Designation level as encoded in the training data (0-5).")
    resource_allocation: float | None = Field(
        ..., ge=1, le=10, allow_inf_nan=False, strict=True,
        description="Whole number 1-10. Null is imputed with the training median.",
    )
    mental_fatigue_score: float | None = Field(
        ..., ge=0, le=10, allow_inf_nan=False, strict=True,
        description="Score 0-10. Null is imputed with the training median.",
    )

    @field_validator("designation", mode="before")
    @classmethod
    def designation_not_bool(cls, value: Any) -> Any:
        if isinstance(value, bool):
            raise ValueError("designation must be an integer between 0 and 5")
        return value

    @field_validator("resource_allocation")
    @classmethod
    def resource_allocation_is_whole(cls, value: float | None) -> float | None:
        if value is not None and not float(value).is_integer():
            raise ValueError("resource_allocation must be a whole number between 1 and 10")
        return value


class FeatureContribution(BaseModel):
    feature: str
    shap_value: float
    direction: Literal["increases_prediction", "decreases_prediction", "no_effect"]


class PredictionResponse(BaseModel):
    model_config = ConfigDict(protected_namespaces=())

    prediction: float
    model_name: str
    model_version: str
    explanation_status: Literal["available", "unavailable"]
    explanations: list[FeatureContribution]
    imputed_features: list[str]
    note: str = SHAP_NOTE


class HealthResponse(BaseModel):
    model_config = ConfigDict(protected_namespaces=())

    status: str
    model_loaded: bool
    model_name: str


# ---------------------------------------------------------------------------
# Model loading
# ---------------------------------------------------------------------------
@dataclass(frozen=True)
class ModelBundle:
    pipeline: Pipeline
    model_name: str
    model_version: str
    feature_names: list[str]
    feature_dtypes: dict[str, Any]
    transformed_to_original: list[str]
    explainer: shap.TreeExplainer | None


def _dense(matrix: Any) -> np.ndarray:
    return matrix.toarray() if hasattr(matrix, "toarray") else np.asarray(matrix)


def _map_transformed_features(
    transformed: list[str],
    originals: list[str],
    transformer_names: list[str] | None = None,
) -> list[str]:
    """Map each transformed column (numeric, one-hot, or missing indicator) to one original feature."""
    prefixes = tuple(f"{name}__" for name in (transformer_names or ()))
    mapping: list[str] = []
    for raw_name in transformed:
        clean = raw_name
        for prefix in prefixes:
            if clean.startswith(prefix):
                clean = clean.removeprefix(prefix)
                break
        if clean.startswith("missingindicator_"):
            clean = clean.removeprefix("missingindicator_")

        exact = [orig for orig in originals if clean == orig]
        if len(exact) == 1:
            mapping.append(exact[0])
            continue

        onehot = [orig for orig in originals if clean.startswith(f"{orig}_")]
        if len(onehot) == 1:
            mapping.append(onehot[0])
            continue

        raise RuntimeError(f"Cannot unambiguously map transformed feature '{raw_name}' to an original feature")
    return mapping


def _get_categorical_components(pipeline: Pipeline) -> tuple[list[str], SimpleImputer, OneHotEncoder]:
    """Locate the categorical transformer by its columns/encoder rather than a hardcoded name."""
    preprocessor = pipeline.named_steps["preprocessor"]
    expected_cat_cols = {"Gender", "Company Type", "WFH Setup Available", "Designation"}

    for _, transformer, columns in preprocessor.transformers_:
        if isinstance(transformer, str):  # skip "drop" / "passthrough"
            continue
        col_list = list(columns) if not isinstance(columns, str) else [columns]
        steps = list(transformer.named_steps.values()) if isinstance(transformer, Pipeline) else [transformer]
        encoder = next((s for s in steps if isinstance(s, OneHotEncoder)), None)
        imputer = next((s for s in steps if isinstance(s, SimpleImputer)), None)

        if encoder is not None or set(col_list) == expected_cat_cols:
            if encoder is None:
                raise RuntimeError("Categorical transformer does not contain a fitted OneHotEncoder")
            if imputer is None:
                raise RuntimeError("Categorical transformer does not contain a fitted SimpleImputer")
            return col_list, imputer, encoder

    raise RuntimeError("Could not locate the categorical transformer in the fitted preprocessor")


def _check_schema_matches_encoder(pipeline: Pipeline) -> None:
    """Fail fast if the request schema's allowed categories differ from the fitted encoder."""
    cat_columns, _, encoder = _get_categorical_components(pipeline)
    schema_values = {
        "Gender": get_args(GenderCategory),
        "Company Type": get_args(CompanyType),
        "WFH Setup Available": get_args(WfhSetup),
        "Designation": get_args(Designation),
    }
    if set(cat_columns) != set(schema_values):
        raise RuntimeError(f"Fitted categorical columns {cat_columns} do not match expected schema columns")
    for column, categories in zip(cat_columns, encoder.categories_):
        if sorted(categories.tolist()) != sorted(schema_values[column]):
            raise RuntimeError(f"Request schema categories do not match the fitted encoder for '{column}'")


def _init_shap_explainer(
    estimator: ExtraTreesRegressor,
    preprocessor: Any,
    background: pd.DataFrame,
) -> shap.TreeExplainer | None:
    """Initialize TreeExplainer without blocking service startup if SHAP is unavailable."""
    try:
        return shap.TreeExplainer(
            estimator,
            data=_dense(preprocessor.transform(background)),
            feature_perturbation="interventional",
        )
    except Exception:
        logger.exception("SHAP initialization failed; service will continue without explanations")
        return None


def load_model_bundle(path: Path = MODEL_PATH) -> ModelBundle:
    artifact: dict[str, Any] = joblib.load(path)
    pipeline: Pipeline = artifact["pipeline"]
    estimator = pipeline.named_steps["model"]
    if not isinstance(estimator, ExtraTreesRegressor):
        raise RuntimeError(f"Expected {EXPECTED_MODEL_NAME}, found {type(estimator).__name__}")

    feature_names = list(artifact["feature_names"])
    if feature_names != list(FIELD_TO_FEATURE.values()) or feature_names != list(pipeline.feature_names_in_):
        raise RuntimeError("Artifact feature names/order do not match the API schema")
    _check_schema_matches_encoder(pipeline)

    preprocessor = pipeline.named_steps["preprocessor"]
    transformed_names = [str(n) for n in preprocessor.get_feature_names_out()]
    transformer_names = [name for name, _, _ in preprocessor.transformers_]
    transformed_to_original = _map_transformed_features(transformed_names, feature_names, transformer_names)

    background: pd.DataFrame = artifact["shap_background"][feature_names]
    explainer = _init_shap_explainer(estimator, preprocessor, background)
    return ModelBundle(
        pipeline=pipeline,
        model_name=type(estimator).__name__,
        model_version=str(artifact["model_version"]),
        feature_names=feature_names,
        feature_dtypes=background.dtypes.to_dict(),
        transformed_to_original=transformed_to_original,
        explainer=explainer,
    )


# ---------------------------------------------------------------------------
# Prediction and explanation
# ---------------------------------------------------------------------------
def build_feature_frame(request: PredictionRequest, bundle: ModelBundle) -> pd.DataFrame:
    """Create a one-row DataFrame with the original column names, order and training dtypes."""
    values = request.model_dump()
    row = {
        feature: (np.nan if values[field] is None else values[field])
        for field, feature in FIELD_TO_FEATURE.items()
    }
    frame = pd.DataFrame([row], columns=bundle.feature_names)
    return frame.astype(bundle.feature_dtypes)


def explain(frame: pd.DataFrame, bundle: ModelBundle) -> list[FeatureContribution]:
    """Local SHAP values, with transformed columns summed back into their original features."""
    if bundle.explainer is None:
        raise RuntimeError("SHAP explainer is not available")
    preprocessor = bundle.pipeline.named_steps["preprocessor"]
    transformed = _dense(preprocessor.transform(frame))
    shap_values = np.asarray(bundle.explainer.shap_values(transformed)).reshape(-1)
    if len(shap_values) != len(bundle.transformed_to_original):
        raise RuntimeError("SHAP value count does not match transformed feature count")

    grouped: dict[str, float] = {}
    for original, value in zip(bundle.transformed_to_original, shap_values):
        grouped[original] = grouped.get(original, 0.0) + float(value)

    ranked = sorted(grouped.items(), key=lambda item: abs(item[1]), reverse=True)
    return [
        FeatureContribution(
            feature=feature,
            shap_value=value,
            direction="increases_prediction" if value > 0 else "decreases_prediction" if value < 0 else "no_effect",
        )
        for feature, value in ranked
    ]


# ---------------------------------------------------------------------------
# Application
# ---------------------------------------------------------------------------
@asynccontextmanager
async def lifespan(app: FastAPI) -> AsyncIterator[None]:
    app.state.bundle = load_model_bundle()
    app.state.api_key = os.environ.get("API_KEY", "")
    if not app.state.api_key:
        logger.warning("API_KEY is not set; /predict will reject all requests.")
    logger.info(
        "Loaded %s version %s (SHAP %s)",
        app.state.bundle.model_name,
        app.state.bundle.model_version,
        "available" if app.state.bundle.explainer is not None else "unavailable",
    )
    yield


app = FastAPI(title="Employee Burn Rate API", version="1.0", lifespan=lifespan)
api_key_header = APIKeyHeader(name="X-API-Key", auto_error=False)


def get_bundle(request: Request) -> ModelBundle:
    return request.app.state.bundle


def require_api_key(request: Request, api_key: str | None = Security(api_key_header)) -> None:
    expected: str = request.app.state.api_key
    if not expected:
        raise HTTPException(status.HTTP_503_SERVICE_UNAVAILABLE, "Service is not configured.")
    if api_key is None or not secrets.compare_digest(api_key.encode(), expected.encode()):
        raise HTTPException(status.HTTP_401_UNAUTHORIZED, "Invalid or missing API key.")


@app.get("/health", response_model=HealthResponse)
def health(request: Request) -> HealthResponse:
    bundle: ModelBundle | None = getattr(request.app.state, "bundle", None)
    return HealthResponse(
        status="healthy" if bundle else "unhealthy",
        model_loaded=bundle is not None,
        model_name=bundle.model_name if bundle else EXPECTED_MODEL_NAME,
    )


@app.post("/predict", response_model=PredictionResponse, dependencies=[Depends(require_api_key)])
def predict(payload: PredictionRequest, bundle: ModelBundle = Depends(get_bundle)) -> PredictionResponse:
    frame = build_feature_frame(payload, bundle)
    try:
        prediction = float(bundle.pipeline.predict(frame)[0])
    except Exception:
        logger.exception("Prediction failed")
        raise HTTPException(status.HTTP_500_INTERNAL_SERVER_ERROR, "Prediction failed.") from None

    if bundle.explainer is None:
        explanations, explanation_status = [], "unavailable"
    else:
        try:
            explanations, explanation_status = explain(frame, bundle), "available"
        except Exception:
            logger.exception("SHAP explanation failed")
            explanations, explanation_status = [], "unavailable"

    imputed = [
        FIELD_TO_FEATURE[f]
        for f in ("gender", "resource_allocation", "mental_fatigue_score")
        if getattr(payload, f) is None
    ]
    return PredictionResponse(
        prediction=prediction,
        model_name=bundle.model_name,
        model_version=bundle.model_version,
        explanation_status=explanation_status,
        explanations=explanations,
        imputed_features=imputed,
    )


if __name__ == "__main__":
    import uvicorn

    uvicorn.run("main:app", host="0.0.0.0", port=int(os.environ.get("PORT", "8000")))
