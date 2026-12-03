# InsightFlow AI — API Documentation

All endpoints under `/api` use JSON (`application/json`) except file upload (`multipart/form-data`) and binary report downloads (`application/pdf` / `.xlsx`). Protected routes require `Authorization: Bearer <jwt>` and workspace authorization via `workspaceId` (query or body) or `X-Workspace-Id` header.

Interactive OpenAPI/Swagger documentation is exposed at `/swagger` when running the API in Development.

## Authentication (`/api/auth`)
- `POST /api/auth/register` — Register user, create default workspace, return JWT + user/workspace profile.
- `POST /api/auth/login` — Authenticate with email/password and return JWT + workspaces.
- `GET /api/auth/me` — Get current authenticated user profile.
- `POST /api/auth/forgot-password` — Request password reset flow.

## Workspaces (`/api/workspaces`)
- `GET /api/workspaces` — List workspaces for authenticated user.
- `GET /api/workspaces/{id}` — Get workspace details.
- `POST /api/workspaces` — Create workspace.

## Datasets (`/api/datasets`)
- `GET /api/datasets?workspaceId=` — List datasets in workspace.
- `POST /api/datasets/upload` — Multipart upload (`.csv`, `.xlsx`) with validation, type inference, and storage.
- `GET /api/datasets/{id}?workspaceId=` — Dataset metadata + column definitions.
- `GET /api/datasets/{id}/preview?workspaceId=&page=1&pageSize=25` — Paginated row preview.
- `GET /api/datasets/{id}/quality?workspaceId=` — Missing-value and duplicate detection report.
- `PUT /api/datasets/{id}/columns?workspaceId=` — Update manual column mappings/types.
- `POST /api/datasets/{id}/import?workspaceId=` — Finalize dataset import into analytical tables.
- `DELETE /api/datasets/{id}?workspaceId=` — Delete dataset and stored file.

## Business Analytics (`/api/analytics`)
All analytics calculations operate dynamically on imported `dataset_rows` scoped by `workspaceId`, optional `datasetId`, `startDate`, and `endDate`:
- `GET /api/analytics/overview` — KPIs (revenue, profit, orders, AOV, profit margin) and top breakdowns.
- `GET /api/analytics/revenue` — Monthly revenue trends.
- `GET /api/analytics/profit` — Monthly profit trends.
- `GET /api/analytics/products` — Top products by revenue/profit.
- `GET /api/analytics/regions` — Regional performance breakdown.
- `GET /api/analytics/categories` — Category performance breakdown.
- `POST /api/analytics/compare` — Compare metrics across two date ranges.

## AI Data Analyst (`/api/ai`)
- `POST /api/ai/chat` — Send natural-language prompt; executes OpenAI tool-calling against validated analytics functions (no raw SQL execution) and returns structured answer, evidence, and optional ECharts config.
- `GET /api/ai/sessions?workspaceId=` — List chat sessions.
- `GET /api/ai/sessions/{id}?workspaceId=` — Retrieve conversation messages.
- `DELETE /api/ai/sessions/{id}?workspaceId=` — Delete chat session.

## Anomaly Detection (`/api/anomalies`)
- `GET /api/anomalies?workspaceId=&datasetId=` — List persisted `AnomalyEventDto` records.
- `POST /api/anomalies/analyze` — Body: `{ workspaceId, datasetId, metric, method }` (`auto | statistical | ml`). Uses Python ML service (Isolation Forest + LOF) + statistical detectors (Z-score, IQR, rolling baseline, MoM % change, regional outlier).

## Sales Forecasting (`/api/forecasting`)
- `GET /api/forecasting?workspaceId=&datasetId=` — List past forecast runs.
- `GET /api/forecasting/{id}?workspaceId=` — Retrieve single forecast run.
- `POST /api/forecasting/predict` — Body: `{ workspaceId, datasetId, metric, horizonMonths, modelType }` (`auto | linear_regression | random_forest`). Performs chronological train/test evaluation (MAE, RMSE, MAPE) and produces future intervals (`lowerBound`, `predictedValue`, `upperBound`).

## Reports & Background Jobs (`/api/reports`)
- `GET /api/reports?workspaceId=` — List report generation jobs and statuses.
- `GET /api/reports/{id}?workspaceId=` — Poll report job details & narrative.
- `POST /api/reports/generate` — Body: `{ workspaceId, datasetId, title }`. Enqueues background job via `Channel<BackgroundWorkItem>` and returns `202 Accepted`.
- `GET /api/reports/{id}/download?workspaceId=&format=pdf|xlsx` — Stream generated QuestPDF (`%PDF`) or ClosedXML (`.xlsx`) file.

## Notifications & Real-Time SignalR (`/api/notifications`, `/hubs/notifications`)
- `GET /api/notifications?workspaceId=` — List workspace notifications.
- `POST /api/notifications/{id}/read?workspaceId=` — Mark notification as read.
- `POST /api/notifications/read-all?workspaceId=` — Mark all workspace notifications as read.
- **SignalR Hub**: `/hubs/notifications` (supports JWT via `access_token` query parameter). Invoke `JoinWorkspace(workspaceId)` to receive `JobProgress` and `NotificationReceived` server events.

## Python FastAPI ML Service (`ml-service` internal API)
- `GET /health` — Service health check.
- `POST /api/ml/anomalies/detect` — Time-series & categorical anomaly detection (Isolation Forest, LOF, Z-score, IQR).
- `POST /api/ml/forecast/predict` — Chronological evaluation & multi-horizon forecasting (Linear Regression & Random Forest).
