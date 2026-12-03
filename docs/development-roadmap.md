# InsightFlow AI — Development Roadmap

- **Phase 1 (Complete)**: Monorepo foundation, .NET 10 Clean Architecture API, PostgreSQL + EF Core Identity + JWT Auth, Workspace foundation, Next.js App Router SaaS shell, theme switching, landing/auth layouts.
- **Phase 2 (Complete)**: Dataset upload (`.csv`, `.xlsx`) with drag-and-drop, column type inference, missing-value & duplicate detection, quality report, manual column mapping, paginated preview, PostgreSQL persistence, workspace-level authorization.
- **Phase 3 (Complete)**: Live Business Analytics Engine calculating KPIs (revenue, profit, orders, AOV, profit margin), monthly trends, product/regional/category breakdowns, date-range filtering, and interactive Apache ECharts visualizations from imported datasets.
- **Phase 4 (Complete)**: OpenAI-powered AI Data Analyst using controlled function/tool calling (no unrestricted SQL), conversation persistence (`chat_sessions`, `chat_messages`), evidence citations, and dynamic inline ECharts charts.
- **Phase 5 (Complete)**: Python FastAPI ML microservice (`ml-service`), statistical & ML anomaly detection (Z-score, IQR, rolling average, % change, Isolation Forest, LOF), sales forecasting with chronological backtesting (MAE, RMSE, MAPE) and prediction intervals, AI-generated executive summaries with grounded fallback, QuestPDF & ClosedXML report exports, Channel-backed background report processing, and live SignalR notifications/progress updates.
- **Phase 6 (Next)**: CI/CD pipelines, Docker image optimization, observability, and cloud deployment hardening.
