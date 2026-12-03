# InsightFlow AI — Database Design

InsightFlow AI uses **PostgreSQL** via Entity Framework Core (`Npgsql.EntityFrameworkCore.PostgreSQL`). Database schema changes are managed with EF Core Migrations (`backend/src/InsightFlow.Infrastructure/Persistence/Migrations`).

## Migrations History

1. `InitialCreate` — ASP.NET Core Identity tables + `workspaces`, `workspace_members`.
2. `AddDatasetsModule` — `datasets`, `dataset_columns`, `dataset_rows`, `dataset_import_jobs`.
3. `AddAiAnalystModule` — `chat_sessions`, `chat_messages`.
4. `AddPhase5Modules` — `anomaly_events`, `forecast_runs`, `report_jobs`, `notifications`.

## Core Tables

### Authentication & Tenancy
- **`AspNetUsers` (`ApplicationUser`)**: Identity user accounts (`Id`, `Email`, `FullName`, `CompanyName`, `CreatedAtUtc`).
- **`workspaces` (`Workspace`)**: Tenant boundary (`Id`, `Name`, `Description`, `OwnerId`, `CreatedAtUtc`, `UpdatedAtUtc`).
- **`workspace_members` (`WorkspaceMember`)**: User-to-workspace membership & role (`Owner`, `Admin`, `Analyst`, `Viewer`).

### Datasets Module (Phase 2)
- **`datasets` (`Dataset`)**: Dataset metadata, status (`Uploaded`, `Validated`, `Imported`, `Failed`), original file name, storage path, row count, column count, quality summary JSON, and workspace ownership.
- **`dataset_columns` (`DatasetColumn`)**: Detected/mapped column schema (`ColumnName`, `NormalizedName`, `InferredType`, `SemanticRole`, `NullCount`, `DistinctCount`, `IsIncluded`).
- **`dataset_rows` (`DatasetRow`)**: Dynamic row records (`RowIndex`, JSONB `RowData` dictionary, `IsDuplicate`) linked to `datasets`.
- **`dataset_import_jobs` (`DatasetImportJob`)**: Tracks import progress, row counts, and errors.

### AI Data Analyst Module (Phase 4)
- **`chat_sessions` (`ChatSession`)**: Per-workspace/dataset conversation headers (`Title`, `WorkspaceId`, `DatasetId`, `UserId`, `CreatedAtUtc`, `UpdatedAtUtc`).
- **`chat_messages` (`ChatMessage`)**: Conversation turns (`Role`, `Content`, `ChartConfigJson`, `ToolCallsJson`, `CreatedAtUtc`).

### Advanced Intelligence & Real-Time Modules (Phase 5)
- **`anomaly_events` (`AnomalyEvent`)**: Persisted anomaly detections (`WorkspaceId`, `DatasetId`, `Metric`, `AnomalyType`, `Severity` (`Low=1`, `Medium=2`, `High=3`), `Period`, `ActualValue`, `ExpectedValue`, `DeviationPercent`, `Detector`, `Explanation`, `CreatedAtUtc`).
- **`forecast_runs` (`ForecastRun`)**: Persisted forecast results & backtest accuracy metrics (`WorkspaceId`, `DatasetId`, `Metric`, `HorizonMonths`, `ModelUsed`, `Engine`, `TrainSize`, `TestSize`, `Mae`, `Rmse`, `Mape`, `HistoricalJson`, `PredictionsJson`, `Disclaimer`, `CreatedAtUtc`).
- **`report_jobs` (`ReportJob`)**: Background executive report jobs (`WorkspaceId`, `DatasetId`, `UserId`, `Title`, `Status` (`Pending=1`, `Processing=2`, `Completed=3`, `Failed=4`), `ProgressPercent`, `ExecutiveSummary`, `RecommendationsJson`, `PdfStoragePath`, `ExcelStoragePath`, `ErrorMessage`, `CreatedAtUtc`, `CompletedAtUtc`).
- **`notifications` (`Notification`)**: Workspace user notifications (`WorkspaceId`, `UserId`, `Title`, `Message`, `Type`, `RelatedEntityId`, `IsRead`, `CreatedAtUtc`).
