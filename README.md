# InsightFlow AI

**Turn Your Data Into Decisions.**

InsightFlow AI is an AI-powered Business Intelligence & Data Analytics SaaS platform built with Next.js (App Router, TypeScript, Tailwind CSS, Apache ECharts, SignalR), ASP.NET Core (.NET 10, Clean Architecture, EF Core, PostgreSQL, Identity, JWT, QuestPDF, ClosedXML, Channel workers), and a Python FastAPI ML microservice (`scikit-learn` / `numpy`).

## Key Capabilities

- **Multi-Tenant Workspaces & Auth**: ASP.NET Core Identity + JWT authentication with workspace-scoped authorization.
- **Dataset Management**: Drag-and-drop CSV/XLSX upload, automatic column type inference, missing-value & duplicate detection, data quality reports, manual column mapping, and PostgreSQL import.
- **Business Analytics**: Real-time KPI calculations (revenue, profit, orders, AOV, profit margin), date filtering, and interactive ECharts for trends, products, regions, and categories.
- **AI Data Analyst**: Natural-language business Q&A backed by OpenAI controlled tool calling against validated analytics services, conversation history, evidence citations, and inline ECharts charts.
- **Anomaly Detection**: Hybrid statistical (Z-score, IQR, rolling baseline, MoM change, regional outliers) + Python ML (Isolation Forest, LOF) detection.
- **Sales Forecasting**: Linear Regression and Random Forest predictions with chronological train/test evaluation (MAE, RMSE, MAPE) and prediction bounds.
- **Executive Reports & Real-Time SignalR**: Asynchronous background report generation (`Channel<T>` worker) producing downloadable PDF (`QuestPDF`) and Excel (`ClosedXML`) reports with live SignalR progress & notification updates.

## Project Structure

- `frontend/` — Next.js 15 App Router SaaS application
- `backend/` — ASP.NET Core Clean Architecture Web API + xUnit tests
- `ml-service/` — Python FastAPI + scikit-learn ML microservice + pytest tests
- `docs/` — [Architecture](docs/architecture.md), [Database Design](docs/database-design.md), [API Documentation](docs/api-documentation.md), and [Development Roadmap](docs/development-roadmap.md)
- `docker-compose.yml` — Local multi-container orchestration (`postgres`, `ml-service`, `backend`, `frontend`)

## Quick Start

### Prerequisites
- Node.js 20+ and npm 10+
- .NET 10 SDK (or .NET 11 SDK with RollForward)
- Python 3.12+ (for local `ml-service`)
- PostgreSQL 16+ (or Docker Desktop)

### 1. Database
Start PostgreSQL via Docker Compose:
```bash
docker compose up -d postgres
```
Or configure your local PostgreSQL connection string in `backend/src/InsightFlow.API/appsettings.Development.json`.

### 2. Python ML Service
```bash
cd ml-service
python -m venv .venv
.\.venv\Scripts\activate   # or source .venv/bin/activate
pip install -r requirements.txt
uvicorn app.main:app --host 127.0.0.1 --port 8000
```

### 3. Backend API
```bash
cd backend
dotnet restore
dotnet build
dotnet run --project src/InsightFlow.API
```
The API will be available at `http://localhost:5000` (Swagger UI at `http://localhost:5000/swagger`, SignalR hub at `/hubs/notifications`).

### 4. Frontend
```bash
cd frontend
cp .env.example .env.local
npm install
npm run dev
```
The app will be available at `http://localhost:3000`.
