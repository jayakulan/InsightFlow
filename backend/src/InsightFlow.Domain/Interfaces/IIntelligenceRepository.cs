using InsightFlow.Domain.Entities;

namespace InsightFlow.Domain.Interfaces;

public interface IIntelligenceRepository
{
    // Anomalies
    Task<IReadOnlyList<AnomalyEvent>> GetAnomaliesAsync(Guid workspaceId, Guid? datasetId, CancellationToken cancellationToken = default);
    Task ReplaceDatasetAnomaliesAsync(Guid datasetId, IEnumerable<AnomalyEvent> events, CancellationToken cancellationToken = default);

    // Forecasts
    Task<IReadOnlyList<ForecastRun>> GetForecastRunsAsync(Guid workspaceId, Guid? datasetId, CancellationToken cancellationToken = default);
    Task<ForecastRun?> GetForecastRunByIdAsync(Guid id, Guid workspaceId, CancellationToken cancellationToken = default);
    Task AddForecastRunAsync(ForecastRun run, CancellationToken cancellationToken = default);

    // Reports
    Task<IReadOnlyList<ReportJob>> GetReportJobsAsync(Guid workspaceId, CancellationToken cancellationToken = default);
    Task<ReportJob?> GetReportJobByIdAsync(Guid id, Guid workspaceId, CancellationToken cancellationToken = default);
    Task<ReportJob?> GetReportJobInternalAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddReportJobAsync(ReportJob job, CancellationToken cancellationToken = default);
    void UpdateReportJob(ReportJob job);

    // Notifications
    Task<IReadOnlyList<Notification>> GetNotificationsAsync(Guid workspaceId, Guid userId, int limit = 30, CancellationToken cancellationToken = default);
    Task<Notification?> GetNotificationByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);
    Task AddNotificationAsync(Notification notification, CancellationToken cancellationToken = default);
    Task MarkAllNotificationsReadAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
}
