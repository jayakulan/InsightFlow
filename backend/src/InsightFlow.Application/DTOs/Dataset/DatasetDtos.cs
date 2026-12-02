using InsightFlow.Domain.Enums;

namespace InsightFlow.Application.DTOs.Dataset;

public sealed record DatasetSummaryDto(
    Guid Id,
    Guid WorkspaceId,
    string Name,
    string OriginalFileName,
    string FileExtension,
    long FileSizeBytes,
    DatasetStatus Status,
    int RowCount,
    int ColumnCount,
    int DuplicateRowCount,
    int MissingValueCount,
    double QualityScore,
    DateTime? ImportedAtUtc,
    DateTime CreatedAtUtc);

public sealed record DatasetColumnDto(
    Guid Id,
    int ColumnIndex,
    string Name,
    string NormalizedName,
    ColumnDataType DetectedType,
    ColumnSemanticRole SemanticRole,
    int NullCount,
    int DistinctCount,
    IReadOnlyList<string> SampleValues,
    bool IsExcluded);

public sealed record DatasetImportJobDto(
    Guid Id,
    ImportJobStatus Status,
    int RowsProcessed,
    int RowsImported,
    int DuplicatesSkipped,
    string? ErrorMessage,
    DateTime StartedAtUtc,
    DateTime? CompletedAtUtc);

public sealed record DatasetDetailDto(
    Guid Id,
    Guid WorkspaceId,
    string Name,
    string OriginalFileName,
    string FileExtension,
    long FileSizeBytes,
    DatasetStatus Status,
    int RowCount,
    int ColumnCount,
    int DuplicateRowCount,
    int MissingValueCount,
    double QualityScore,
    DateTime? ImportedAtUtc,
    DateTime CreatedAtUtc,
    IReadOnlyList<DatasetColumnDto> Columns,
    IReadOnlyList<DatasetImportJobDto> ImportJobs);

public sealed record DatasetPreviewRowDto(
    int RowIndex,
    bool IsDuplicate,
    bool HasMissingValues,
    Dictionary<string, string?> Values);

public sealed record DatasetPreviewDto(
    Guid DatasetId,
    int Page,
    int PageSize,
    int TotalRows,
    int TotalPages,
    IReadOnlyList<DatasetColumnDto> Columns,
    IReadOnlyList<DatasetPreviewRowDto> Rows);

public sealed record ColumnQualityDto(
    string Name,
    ColumnDataType DetectedType,
    ColumnSemanticRole SemanticRole,
    int NullCount,
    double MissingPercentage,
    int DistinctCount);

public sealed record DatasetQualityReportDto(
    Guid DatasetId,
    string DatasetName,
    int TotalRows,
    int TotalColumns,
    int TotalCells,
    int MissingValueCount,
    int DuplicateRowCount,
    double CompletenessPercentage,
    double UniquenessPercentage,
    double QualityScore,
    IReadOnlyList<ColumnQualityDto> Columns,
    IReadOnlyList<string> Recommendations);

public sealed record UpdateColumnMappingItem(
    Guid ColumnId,
    ColumnDataType DetectedType,
    ColumnSemanticRole SemanticRole,
    bool IsExcluded);

public sealed record UpdateDatasetColumnsRequest(
    IReadOnlyList<UpdateColumnMappingItem> Columns);

public sealed record ConfirmDatasetImportRequest(
    bool RemoveDuplicates = false);

public sealed record UploadDatasetInput(
    Guid WorkspaceId,
    Guid UserId,
    string? DatasetName,
    string FileName,
    long FileSizeBytes,
    Stream FileStream);
