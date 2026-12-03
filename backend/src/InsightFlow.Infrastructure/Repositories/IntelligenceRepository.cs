using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Interfaces;
using InsightFlow.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace InsightFlow.Infrastructure.Repositories;

public sealed class IntelligenceRepository(InsightFlowDbContext dbContext) : IIntelligenceRepository
{
    public async Task<IReadOnlyList<AnomalyEvent>> GetAnomaliesAsync(
        Guid workspaceId,
        Guid? datasetId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AnomalyEvents
            .Include(a => a.Dataset)
            .Where(a => a.WorkspaceId == workspaceId);

        if (datasetId.HasValue)
        {
            query = query.Where(a => a.DatasetId == datasetId.Value);
        }

        return await query
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task ReplaceDatasetAnomaliesAsync(
        Guid datasetId,
        IEnumerable<AnomalyEvent> events,
        CancellationToken cancellationToken = default)
    {
        await dbContext.AnomalyEvents
            .Where(a => a.DatasetId == datasetId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.AnomalyEvents.AddRangeAsync(events, cancellationToken);
    }

    public async Task<IReadOnlyList<ForecastRun>> GetForecastRunsAsync(
        Guid workspaceId,
        Guid? datasetId,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ForecastRuns
            .Include(f => f.Dataset)
            .Where(f => f.WorkspaceId == workspaceId);

        if (datasetId.HasValue)
        {
            query = query.Where(f => f.DatasetId == datasetId.Value);
        }

        return await query
            .OrderByDescending(f => f.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<ForecastRun?> GetForecastRunByIdAsync(
        Guid id,
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ForecastRuns
            .Include(f => f.Dataset)
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id && f.WorkspaceId == workspaceId, cancellationToken);
    }

    public async Task AddForecastRunAsync(ForecastRun run, CancellationToken cancellationToken = default)
    {
        await dbContext.ForecastRuns.AddAsync(run, cancellationToken);
    }

    public async Task<IReadOnlyList<ReportJob>> GetReportJobsAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ReportJobs
            .Include(r => r.Dataset)
            .Where(r => r.WorkspaceId == workspaceId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<ReportJob?> GetReportJobByIdAsync(
        Guid id,
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ReportJobs
            .Include(r => r.Dataset)
            .FirstOrDefaultAsync(r => r.Id == id && r.WorkspaceId == workspaceId, cancellationToken);
    }

    public async Task<ReportJob?> GetReportJobInternalAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ReportJobs
            .Include(r => r.Dataset)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task AddReportJobAsync(ReportJob job, CancellationToken cancellationToken = default)
    {
        await dbContext.ReportJobs.AddAsync(job, cancellationToken);
    }

    public void UpdateReportJob(ReportJob job)
    {
        dbContext.ReportJobs.Update(job);
    }

    public async Task<IReadOnlyList<Notification>> GetNotificationsAsync(
        Guid workspaceId,
        Guid userId,
        int limit = 30,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Notifications
            .Where(n => n.WorkspaceId == workspaceId && n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(limit)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Notification?> GetNotificationByIdAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, cancellationToken);
    }

    public async Task AddNotificationAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        await dbContext.Notifications.AddAsync(notification, cancellationToken);
    }

    public async Task MarkAllNotificationsReadAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Notifications
            .Where(n => n.WorkspaceId == workspaceId && n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true), cancellationToken);
    }
}
