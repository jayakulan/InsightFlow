using InsightFlow.Domain.Enums;

namespace InsightFlow.Application.DTOs.Intelligence;

// Anomaly Detection
public sealed record AnalyzeAnomaliesRequest(
    Guid WorkspaceId,
    Guid DatasetId,
    string Metric = "Revenue",
    string Method = "auto"); // auto | statistical | ml

public sealed record AnomalyEventDto(
    Guid Id,
    Guid DatasetId,
    string DatasetName,
    string Metric,
    string AnomalyType,
    AnomalySeverity Severity,
    string Period,
    decimal ActualValue,
    decimal ExpectedValue,
    decimal DeviationPercent,
    string Detector,
    string Explanation,
    DateTime CreatedAtUtc);

public sealed record AnalyzeAnomaliesResultDto(
    Guid DatasetId,
    string DatasetName,
    string EngineUsed,
    int PointsAnalyzed,
    int AnomaliesDetected,
    IReadOnlyList<AnomalyEventDto> Anomalies);

// Sales Forecasting
public sealed record GenerateForecastRequest(
    Guid WorkspaceId,
    Guid DatasetId,
    string Metric = "Revenue",
    int HorizonMonths = 3,
    string ModelType = "auto"); // auto | linear_regression | random_forest

public sealed record ForecastHistoricalPointDto(
    string Period,
    string Label,
    decimal ActualValue);

public sealed record ForecastPredictedPointDto(
    string Period,
    string Label,
    decimal PredictedValue,
    decimal LowerBound,
    decimal UpperBound);

public sealed record ForecastEvaluationDto(
    int TrainSize,
    int TestSize,
    decimal Mae,
    decimal Rmse,
    decimal? Mape);

public sealed record ForecastRunDto(
    Guid Id,
    Guid DatasetId,
    string DatasetName,
    string Metric,
    int HorizonMonths,
    string ModelUsed,
    string Engine,
    ForecastEvaluationDto Evaluation,
    IReadOnlyList<ForecastHistoricalPointDto> Historical,
    IReadOnlyList<ForecastPredictedPointDto> Predictions,
    string Disclaimer,
    DateTime CreatedAtUtc);

// AI Executive Reports
public sealed record GenerateReportRequest(
    Guid WorkspaceId,
    Guid DatasetId,
    string? Title = null);

public sealed record ReportJobDto(
    Guid Id,
    Guid WorkspaceId,
    Guid DatasetId,
    string DatasetName,
    string Title,
    ReportJobStatus Status,
    int ProgressPercent,
    string? ProgressMessage,
    string? ExecutiveSummary,
    IReadOnlyList<string> Recommendations,
    bool HasPdf,
    bool HasExcel,
    string? ErrorMessage,
    DateTime CreatedAtUtc,
    DateTime? CompletedAtUtc);

// Notifications & SignalR Progress
public sealed record NotificationDto(
    Guid Id,
    Guid WorkspaceId,
    string Title,
    string Message,
    string Category,
    bool IsRead,
    Guid? RelatedEntityId,
    DateTime CreatedAtUtc);

public sealed record JobProgressDto(
    string JobType,
    Guid JobId,
    Guid WorkspaceId,
    string Status,
    int ProgressPercent,
    string Message);
