# InsightFlow AI — Architecture Overview

## Multi-Service System Architecture

InsightFlow AI combines three coordinated services:

1. **Frontend (`frontend/`)** — Next.js 15 App Router (React, TypeScript, Tailwind CSS, Apache ECharts, `@microsoft/signalr`)
2. **Backend API (`backend/`)** — ASP.NET Core Clean Architecture (.NET 10 / .NET 11 RollForward), PostgreSQL + EF Core, ASP.NET Identity + JWT, QuestPDF, ClosedXML, OpenAI tool-calling, Channel BackgroundService, and SignalR Hub (`/hubs/notifications`)
3. **Python ML Service (`ml-service/`)** — FastAPI + scikit-learn + NumPy microservice providing Isolation Forest / Local Outlier Factor anomaly detection and Linear Regression / Random Forest time-series forecasting with automatic statistical fallback.

## Clean Architecture (.NET Backend)
- **InsightFlow.Domain**: Core entities (`ApplicationUser`, `Workspace`, `WorkspaceMember`, `Dataset`, `DatasetColumn`, `DatasetRow`, `DatasetImportJob`, `ChatSession`, `ChatMessage`, `AnomalyEvent`, `ForecastRun`, `ReportJob`, `Notification`), enums, and repository interfaces with zero external dependencies.
- **InsightFlow.Application**: Business services (`AuthService`, `WorkspaceService`, `DatasetService`, `AnalyticsService`, `AiAnalystService`, `AnomalyDetectionService`, `ForecastingService`, `ReportService`, `NotificationService`), FluentValidation validators, DTOs, and OpenAI controlled tool definitions.
- **InsightFlow.Infrastructure**: EF Core (`InsightFlowDbContext`), PostgreSQL Npgsql provider, local file storage, `MlServiceClient` (typed `HttpClient` calling `ml-service` with resilient statistical fallback), `ReportDocumentGenerator` (QuestPDF & ClosedXML), `BackgroundJobQueue` (`Channel<T>`) + `BackgroundJobWorker` (`BackgroundService`), and JWT/SignalR auth setup.
- **InsightFlow.API**: REST controllers (`Auth`, `Workspaces`, `Datasets`, `Analytics`, `Ai`, `Anomalies`, `Forecasting`, `Reports`, `Notifications`, `Health`), global exception handling middleware, `NotificationHub`, and `SignalRRealtimeNotifier`.

## Frontend (Next.js App Router)
- Route groups `(auth)` for Login, Register, Forgot Password and `(dashboard)` for Overview, AI Data Analyst, Analytics, Datasets, Forecasting, Anomaly Detection, Reports, and Settings.
- Centralized API client (`src/lib/api/client.ts`) with JWT bearer injection and structured error handling.
- Zustand (`src/stores/`) for auth, workspace, and real-time notifications/job progress state + `@microsoft/signalr` hook (`src/hooks/use-signalr.ts`).
- Apache ECharts for interactive revenue/profit/product/regional charts, forecasting interval bands, and AI-generated visualizations.
