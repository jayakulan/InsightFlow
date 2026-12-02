# InsightFlow AI

**Turn Your Data Into Decisions.**

InsightFlow AI is an AI-powered Business Intelligence & Data Analytics SaaS platform built with Next.js (App Router, TypeScript, Tailwind CSS, Apache ECharts), ASP.NET Core (.NET 10, Clean Architecture, EF Core, PostgreSQL, Identity, JWT), and a Python FastAPI ML service (planned for later phases).

## Project Structure

- `frontend/` — Next.js App Router SaaS application
- `backend/` — ASP.NET Core .NET 10 Clean Architecture Web API
- `ml-service/` — Python FastAPI service for ML forecasting & anomaly detection (Phase 5)
- `docs/` — Architecture, database, API, and roadmap documentation
- `docker-compose.yml` — Local multi-container orchestration

## Quick Start (Phase 1)

### Prerequisites
- Node.js 20+ and npm 10+
- .NET 10 SDK
- PostgreSQL 16+ (or Docker Desktop)

### 1. Database
Start PostgreSQL via Docker Compose:
```bash
docker compose up -d postgres
```
Or configure your local PostgreSQL connection string in `backend/src/InsightFlow.API/appsettings.Development.json`.

### 2. Backend
```bash
cd backend
dotnet restore
dotnet build
dotnet run --project src/InsightFlow.API
```
The API will be available at `http://localhost:5000` (Swagger UI at `http://localhost:5000/swagger`).

### 3. Frontend
```bash
cd frontend
cp .env.example .env.local
npm install
npm run dev
```
The app will be available at `http://localhost:3000`.
