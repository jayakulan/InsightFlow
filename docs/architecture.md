# InsightFlow AI — Architecture Overview

## Clean Architecture (.NET 10 Backend)
- **InsightFlow.Domain**: Core entities (`ApplicationUser`, `Workspace`, `WorkspaceMember`), enums, and repository/domain abstractions with zero external dependencies.
- **InsightFlow.Application**: Use cases, DTOs, FluentValidation validators, and service interfaces (`IAuthService`, `IWorkspaceService`, `ITokenService`).
- **InsightFlow.Infrastructure**: EF Core (`InsightFlowDbContext`), PostgreSQL Npgsql provider, ASP.NET Core Identity, JWT token generation, and repository implementations.
- **InsightFlow.API**: Thin REST controllers, global exception handling middleware, Swagger/OpenAPI, CORS, and SignalR/health endpoints.

## Frontend (Next.js App Router)
- Route groups `(auth)` for Login, Register, Forgot Password and `(dashboard)` for authenticated SaaS shell.
- Centralized API client (`src/lib/api/client.ts`) with JWT bearer injection and structured error handling.
- Zustand (`src/stores/`) for auth/workspace/UI state + TanStack Query for server state.
- Apache ECharts for interactive charts with dark/light theme support.
