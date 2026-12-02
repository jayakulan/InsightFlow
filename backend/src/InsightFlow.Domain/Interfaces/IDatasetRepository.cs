using InsightFlow.Domain.Entities;

namespace InsightFlow.Domain.Interfaces;

public interface IDatasetRepository
{
    Task<IReadOnlyList<Dataset>> GetByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Dataset>> GetImportedByWorkspaceAsync(Guid workspaceId, CancellationToken cancellationToken = default);
    Task<Dataset?> GetByIdWithDetailsAsync(Guid datasetId, Guid workspaceId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DatasetRow>> GetAllRowsAsync(Guid datasetId, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<DatasetRow> Rows, int TotalCount)> GetPreviewRowsAsync(
        Guid datasetId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task AddAsync(Dataset dataset, CancellationToken cancellationToken = default);
    Task AddRowsAsync(IEnumerable<DatasetRow> rows, CancellationToken cancellationToken = default);
    Task AddImportJobAsync(DatasetImportJob job, CancellationToken cancellationToken = default);
    Task<int> DeleteDuplicateRowsAsync(Guid datasetId, CancellationToken cancellationToken = default);
    void Update(Dataset dataset);
    void Remove(Dataset dataset);
}
