using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.DTOs.Intelligence;

namespace InsightFlow.Application.Interfaces;

public interface IAnomalyDetectionService
{
    Task<IReadOnlyList<AnomalyEventDto>> GetAnomaliesAsync(
        Guid workspaceId,
        Guid? datasetId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<AnalyzeAnomaliesResultDto> AnalyzeAsync(
        AnalyzeAnomaliesRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public interface IForecastingService
{
    Task<IReadOnlyList<ForecastRunDto>> GetForecastRunsAsync(
        Guid workspaceId,
        Guid? datasetId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ForecastRunDto> GetByIdAsync(
        Guid id,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ForecastRunDto> GenerateForecastAsync(
        GenerateForecastRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<IReadOnlyList<ReportJobDto>> GetReportsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ReportJobDto> GetByIdAsync(
        Guid id,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ReportJobDto> EnqueueReportAsync(
        GenerateReportRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task ProcessReportJobAsync(Guid reportJobId, CancellationToken cancellationToken = default);

    Task<(byte[] Content, string ContentType, string FileName)> DownloadAsync(
        Guid id,
        Guid workspaceId,
        Guid userId,
        string format,
        CancellationToken cancellationToken = default);
}

public interface INotificationService
{
    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task MarkReadAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);

    Task<NotificationDto> CreateAndPushAsync(
        Guid workspaceId,
        Guid userId,
        string title,
        string message,
        string category,
        Guid? relatedEntityId = null,
        CancellationToken cancellationToken = default);
}

public sealed record MlTimeSeriesPoint(string Period, decimal Value, decimal? SecondaryValue = null);

public sealed record MlDetectedAnomaly(
    string Period,
    string Metric,
    string AnomalyType,
    string Severity,
    decimal ActualValue,
    decimal ExpectedValue,
    decimal DeviationPercent,
    string Detector,
    string Explanation);

public sealed record MlAnomalyResponse(
    string Engine,
    int PointsAnalyzed,
    IReadOnlyList<MlDetectedAnomaly> Anomalies);

public sealed record MlForecastResponse(
    string ModelUsed,
    string Engine,
    ForecastEvaluationDto Evaluation,
    IReadOnlyList<ForecastPredictedPointDto> Predictions,
    string Disclaimer);

public interface IMlServiceClient
{
    Task<MlAnomalyResponse?> DetectAnomaliesAsync(
        string metricName,
        string method,
        IReadOnlyList<MlTimeSeriesPoint> points,
        CancellationToken cancellationToken = default);

    Task<MlForecastResponse?> PredictForecastAsync(
        string metricName,
        int horizonMonths,
        string modelType,
        IReadOnlyList<MlTimeSeriesPoint> points,
        CancellationToken cancellationToken = default);
}

public sealed record ReportDocumentInput(
    string Title,
    string DatasetName,
    DateTime GeneratedAtUtc,
    string ExecutiveSummary,
    IReadOnlyList<string> Recommendations,
    AnalyticsOverviewDto Overview,
    IReadOnlyList<AnomalyEventDto> Anomalies,
    ForecastRunDto? LatestForecast);

public interface IReportDocumentGenerator
{
    byte[] GeneratePdf(ReportDocumentInput input);
    byte[] GenerateExcel(ReportDocumentInput input);
}

public interface IBackgroundJobQueue
{
    ValueTask EnqueueAsync(Func<IServiceProvider, CancellationToken, Task> workItem, CancellationToken cancellationToken = default);
    ValueTask<Func<IServiceProvider, CancellationToken, Task>> DequeueAsync(CancellationToken cancellationToken);
}

public interface IRealtimeNotifier
{
    Task SendJobProgressAsync(JobProgressDto progress, CancellationToken cancellationToken = default);
    Task SendNotificationAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken = default);
}
