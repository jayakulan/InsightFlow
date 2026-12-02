using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Interfaces;
using InsightFlow.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace InsightFlow.Infrastructure.Repositories;

public sealed class DatasetRepository(InsightFlowDbContext dbContext) : IDatasetRepository
{
    public async Task<IReadOnlyList<Dataset>> GetByWorkspaceAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Datasets
            .Where(d => d.WorkspaceId == workspaceId)
            .OrderByDescending(d => d.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Dataset>> GetImportedByWorkspaceAsync(
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Datasets
            .Include(d => d.Columns)
            .Where(d => d.WorkspaceId == workspaceId && d.Status == Domain.Enums.DatasetStatus.Imported)
            .OrderByDescending(d => d.ImportedAtUtc ?? d.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Dataset?> GetByIdWithDetailsAsync(
        Guid datasetId,
        Guid workspaceId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Datasets
            .Include(d => d.Columns)
            .Include(d => d.ImportJobs)
            .FirstOrDefaultAsync(
                d => d.Id == datasetId && d.WorkspaceId == workspaceId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<DatasetRow>> GetAllRowsAsync(
        Guid datasetId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.DatasetRows
            .Where(r => r.DatasetId == datasetId)
            .OrderBy(r => r.RowIndex)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<DatasetRow> Rows, int TotalCount)> GetPreviewRowsAsync(
        Guid datasetId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.DatasetRows
            .Where(r => r.DatasetId == datasetId)
            .AsNoTracking();

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(r => r.RowIndex)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (rows, totalCount);
    }

    public async Task AddAsync(Dataset dataset, CancellationToken cancellationToken = default)
    {
        await dbContext.Datasets.AddAsync(dataset, cancellationToken);
    }

    public async Task AddRowsAsync(IEnumerable<DatasetRow> rows, CancellationToken cancellationToken = default)
    {
        await dbContext.DatasetRows.AddRangeAsync(rows, cancellationToken);
    }

    public async Task AddImportJobAsync(DatasetImportJob job, CancellationToken cancellationToken = default)
    {
        await dbContext.DatasetImportJobs.AddAsync(job, cancellationToken);
    }

    public async Task<int> DeleteDuplicateRowsAsync(Guid datasetId, CancellationToken cancellationToken = default)
    {
        return await dbContext.DatasetRows
            .Where(r => r.DatasetId == datasetId && r.IsDuplicate)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public void Update(Dataset dataset)
    {
        dbContext.Datasets.Update(dataset);
    }

    public void Remove(Dataset dataset)
    {
        dbContext.Datasets.Remove(dataset);
    }
}
