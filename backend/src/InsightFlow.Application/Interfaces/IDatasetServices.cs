using InsightFlow.Domain.Enums;

namespace InsightFlow.Application.Interfaces;

public sealed record ParsedColumnInfo(
    int ColumnIndex,
    string Name,
    string NormalizedName,
    ColumnDataType DetectedType,
    ColumnSemanticRole SemanticRole,
    int NullCount,
    int DistinctCount,
    IReadOnlyList<string> SampleValues);

public sealed record ParsedRowInfo(
    int RowIndex,
    bool IsDuplicate,
    bool HasMissingValues,
    Dictionary<string, string?> Values);

public sealed record ParsedDatasetResult(
    IReadOnlyList<ParsedColumnInfo> Columns,
    IReadOnlyList<ParsedRowInfo> Rows,
    int DuplicateRowCount,
    int MissingValueCount,
    double QualityScore);

public interface IDatasetParser
{
    Task<ParsedDatasetResult> ParseAsync(
        Stream fileStream,
        string fileExtension,
        CancellationToken cancellationToken = default);
}

public interface IFileStorageService
{
    Task<string> SaveAsync(
        Guid workspaceId,
        Guid datasetId,
        string originalFileName,
        Stream content,
        CancellationToken cancellationToken = default);

    Task<string> SaveBytesAsync(
        Guid workspaceId,
        string subFolder,
        string fileName,
        byte[] content,
        CancellationToken cancellationToken = default);

    Task<byte[]> ReadBytesAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteIfExistsAsync(string storageKey, CancellationToken cancellationToken = default);
}

public interface IDatasetService
{
    Task<IReadOnlyList<DTOs.Dataset.DatasetSummaryDto>> GetWorkspaceDatasetsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<DTOs.Dataset.DatasetDetailDto> UploadAsync(
        DTOs.Dataset.UploadDatasetInput input,
        CancellationToken cancellationToken = default);

    Task<DTOs.Dataset.DatasetDetailDto> GetByIdAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<DTOs.Dataset.DatasetPreviewDto> GetPreviewAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<DTOs.Dataset.DatasetQualityReportDto> GetQualityReportAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<DTOs.Dataset.DatasetDetailDto> UpdateColumnsAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        DTOs.Dataset.UpdateDatasetColumnsRequest request,
        CancellationToken cancellationToken = default);

    Task<DTOs.Dataset.DatasetDetailDto> ConfirmImportAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        DTOs.Dataset.ConfirmDatasetImportRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
