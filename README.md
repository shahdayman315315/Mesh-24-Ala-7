# Mesh 24/7
## Employee Burnout Monitoring & Risk Prediction Platform

Mesh 24/7 is an employee burnout monitoring and risk-estimation platform designed to help employees understand their burnout risk through structured check-ins and machine learning predictions.

The project consists of three main components:

- **Backend:** C# / ASP.NET Core
- **Machine Learning Service:** Python / FastAPI
- **Mobile Application:** Flutter

---

## Table of Contents

1. [Project Overview](#project-overview)
2. [Team Members](#team-members)
3. [Key Features](#key-features)
4. [System Architecture](#system-architecture)
5. [Application Workflow](#application-workflow)
6. [Backend](#backend)
7. [Mobile Application](#mobile-application)
8. [Machine Learning Model](#machine-learning-model)
9. [Business Rules](#business-rules)
10. [Data Management and Privacy](#data-management-and-privacy)
11. [Project Structure](#project-structure)
12. [Technology Stack](#technology-stack)
13. [Project Status](#project-status)
14. [Project Demo](#project-demo)

---

## Project Overview

Employee burnout can negatively affect productivity, mental well-being, and workplace performance.

Mesh 24/7 addresses this challenge by providing a structured employee check-in system supported by a machine learning regression model that estimates employee Burn Rate based on work-related factors.

The platform connects employee data collection, backend processing, machine learning inference, and explainable results in one integrated system.

## Team Members

- Shahd Ayman
- Alia Harb
- Aya El-Desouky
- Mariam Abdelhamid

---

## Key Features

- Employee work profile management.
- Employee check-ins.
- Continuous Burn Rate prediction using machine learning regression.
- Explainable predictions using SHAP.
- Backend-based interpretation of predicted risk levels.
- Individual prediction history.
- Secure employee data ownership and privacy.

## System Architecture

The system follows a multi-layer architecture connecting the Flutter mobile application, ASP.NET Core backend, database, and Python-based machine learning service.

```mermaid
flowchart TD
    A[Flutter Mobile Application] --> B[ASP.NET Core Web API]
    B --> C[Authentication and Business Logic]
    C --> D[(Database)]
    B --> E[FastAPI ML Service]
    E --> F[Burnout Regression Model]
    F --> G[SHAP Explainability]
    G --> E
    E --> B
    B --> D
    B --> A
```

### Main Components

| Component | Responsibility |
|---|---|
| Mobile Application | User interface, profiles, check-ins, and results |
| Backend | Authentication, business rules, data management, and ML integration |
| Database | Stores users, profiles, check-ins, snapshots, and predictions |
| ML Service | Generates continuous Burn Rate predictions and explanations |

The mobile application communicates with the .NET backend. The backend is responsible for communicating with the FastAPI machine learning service.

---

## Application Workflow

1. The employee creates an account and authenticates.
2. The employee completes their work profile.
3. The employee submits a burnout check-in.
4. The backend saves the check-in and a snapshot of the employee's profile.
5. The backend sends the supported features to the ML service.
6. The regression model predicts a continuous Burn Rate value.
7. SHAP generates feature-level explanations.
8. The backend stores the prediction and its explanation.
9. The employee views the result through the mobile application.

If prediction processing fails, the submitted check-in remains saved and can be retried without creating a new check-in.

---

## Backend

The backend is developed using **C# and ASP.NET Core**, following a layered architecture.

### Main Responsibilities

- User authentication and ownership enforcement.
- Work profile management.
- Check-in submission and validation.
- Profile snapshot creation.
- Machine learning service integration.
- Prediction and explanation persistence.
- Risk level interpretation based on backend-defined thresholds.
- Retry and processing status management.

### Prediction Processing Statuses

| Status | Description |
|---|---|
| Pending | Waiting for prediction processing |
| Processing | Prediction request is being processed |
| Completed | Prediction completed successfully |
| Failed | Prediction processing failed |

A check-in can be retried after failure. The system stores attempt metadata directly on the CheckIn record for the MVP.

---

## Mobile Application

The mobile application is developed using **Flutter**.

It provides the employee-facing interface for interacting with the platform.

### Main Functional Areas

- Registration and login.
- Work profile setup and management.
- Burnout check-in forms.
- Prediction results.
- Burn Rate visualization.
- SHAP-based explanation display.
- Previous check-in and prediction records.

The application communicates with the backend through its API rather than calling the ML service directly.

---

## Machine Learning Model

The ML component is developed using **Python** and exposed through **FastAPI**.

### Model Type and Objective

Mesh 24/7 uses a **Regression Model**, not a Classification Model.

The model predicts employee Burn Rate as a continuous numerical value between 0 and 1.

The model does not directly predict categories such as Low, Moderate, or High. Any risk-level interpretation is handled separately by the backend using predefined thresholds.

### Input Features

The model uses six core features:

| Feature | Description |
|---|---|
| Gender | Employee gender |
| Company Type | Type of company |
| WFH Setup Available | Whether work-from-home setup is available |
| Designation | Employee designation level |
| Resource Allocation | Employee resource allocation |
| Mental Fatigue Score | Employee mental fatigue score |

The API feature names and supported values must remain consistent between the backend and ML service.

**Important:** Work Hours per Day is stored in the employee profile and included in the check-in profile snapshot, but it is not used as an input to the current ML model or as a SHAP explanation factor.

### Dataset Overview

The notebook uses `enriched_employee_dataset.csv`.

| Property | Value |
|---|---:|
| Total Rows | 22,750 |
| Total Columns | 17 |
| Duplicate Rows | 0 |
| Unique Employee IDs | 22,750 |
| Missing Resource Allocation | 1,381 |
| Missing Mental Fatigue Score | 2,117 |
| Missing Target Values | 1,124 |

Rows with missing or invalid target values are excluded from model training and evaluation.

### Training Pipeline

The notebook follows these main steps:

1. Dataset inspection and validation.
2. Feature and target selection.
3. Data preprocessing.
4. Train-test split (80/20).
5. Comparison of ExtraTreesRegressor and HistGradientBoostingRegressor.
6. Hyperparameter tuning.
7. Final test-set evaluation.

**Primary Evaluation Metric:** Mean Absolute Error (MAE).

Other evaluation metrics include MSE, RMSE, and R².

Final model selection and evaluation results should be documented once the final notebook outputs are confirmed.

### Explainability with SHAP

SHAP is used to explain how the model's input features contribute to each prediction.

The explanation layer helps employees understand the factors influencing their predicted Burn Rate.

The result structure supports:

- Feature names.
- SHAP values.
- Contribution directions.
- Imputed feature names.
- Model information and notes.

Work Hours per Day is not displayed as a prediction explanation factor.

---

## Business Rules

The following rules define the agreed baseline behavior of the platform.

### User Ownership and Privacy

- Each work profile, check-in, prediction, and explanation belongs to one authenticated user.
- Ownership is determined by the authenticated backend identity.
- Individual employee results are private and must not be exposed to employers or other users.

### Work Profile

The work profile contains:

- Gender
- Company Type
- Designation
- Work Hours per Day
- WFH Setup

Work Hours per Day is stored for application use but is not sent to the ML model.

### Check-ins and Profile Snapshots

- Employees can submit multiple check-ins in the same week.
- Submitted check-ins are immutable through the application.
- Each check-in has a one-to-one profile snapshot.
- Historical snapshots remain unchanged when the employee updates their profile.
- The check-in and its snapshot are saved before requesting an external prediction.

### Prediction and Retry

- A failed prediction does not delete the submitted check-in.
- The same check-in can be retried.
- A check-in stores at most one successful prediction.
- Attempt metadata is stored directly on the CheckIn record for the MVP.
- A newer pending or failed check-in does not replace the latest successfully completed prediction.

### Backend Risk Interpretation

The regression model returns a continuous Burn Rate value between 0 and 1.

The backend may interpret this value as a risk level using predefined thresholds:

- Low
- Moderate
- High

These categories are not outputs of a classification model. The exact thresholds remain subject to product validation and final approval.

---

## Data Management and Privacy

The platform follows user-level data ownership and privacy principles.

Key considerations include:

- Every employee accesses only their own data.
- Historical check-ins preserve their original profile snapshots.
- Prediction failures do not remove submitted check-ins.
- Sensitive technical errors are not exposed to users.
- The backend enforces ownership independently of client-provided IDs.

---

## Project Structure

```text
Mesh247/
│
├── Backend/
│   ├── Mesh247.Domain/
│   ├── Mesh247.Application/
│   ├── Mesh247.Infrastructure/
│   ├── Mesh247.WebApi/
│   ├── tests/
│   │   └── Mesh247.UnitTests/
│   └── docs/
│
├── ML-Model/
│   ├── employee_burn_rate_final.ipynb
│   ├── enriched_employee_dataset.csv
│   └── ml_api/
│
└── Mobile/
    ├── android/
    ├── assets/
    └── ios/
```

---

## Technology Stack

| Area | Technologies |
|---|---|
| Backend | C#, ASP.NET Core |
| Architecture | Layered Architecture |
| Machine Learning | Python, Scikit-learn |
| ML API | FastAPI |
| Explainability | SHAP |
| Mobile | Flutter, Dart |
| Data Processing | Pandas, NumPy |
| Model Evaluation | MAE, MSE, RMSE, R² |

---

## Project Status

The project is being developed across three integrated components:

- Backend API and business logic.
- Machine learning regression model and inference API.
- Flutter mobile application.

Some product and technical decisions remain open, including:

- Final backend risk interpretation thresholds.
- Designation labels and their user-facing meanings.
- Explanation display format.
- Retry limits and automatic retry behavior.
- Next check-in scheduling.
- Account and data deletion policies.
- Authentication and email verification details.

These decisions will be finalized during implementation and validation.

---

## Project Demo

**Project Demonstration Video:**

[Demo Video Link Here](https://drive.google.com/file/d/1l1lx5-vah1-3vKBNRIlky63nB5zu1-Tg/view?usp=sharing)

---

## Project Vision

Mesh 24/7 aims to make employee burnout risk more visible and understandable through structured data collection, continuous machine learning predictions, and explainable results.

The goal is to support employee awareness and encourage better workplace well-being decisions.
