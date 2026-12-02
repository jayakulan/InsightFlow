using System.Text.Json;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Dataset;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed class DatasetService(
    IDatasetRepository datasetRepository,
    IWorkspaceRepository workspaceRepository,
    IFileStorageService fileStorageService,
    IDatasetParser datasetParser,
    IUnitOfWork unitOfWork) : IDatasetService
{
    public const long MaxFileSizeBytes = 25 * 1024 * 1024; // 25 MB
    private static readonly HashSet<string> AllowedExtensions = [".csv", ".xlsx", ".xls"];

    public async Task<IReadOnlyList<DatasetSummaryDto>> GetWorkspaceDatasetsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: false, cancellationToken);

        var datasets = await datasetRepository.GetByWorkspaceAsync(workspaceId, cancellationToken);
        return datasets.Select(MapSummary).ToList();
    }

    public async Task<DatasetDetailDto> UploadAsync(
        UploadDatasetInput input,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(input.WorkspaceId, input.UserId, requireWrite: true, cancellationToken);

        if (input.FileSizeBytes <= 0)
        {
            throw new BadRequestException("Uploaded file is empty.");
        }

        if (input.FileSizeBytes > MaxFileSizeBytes)
        {
            throw new BadRequestException($"File size exceeds the {MaxFileSizeBytes / (1024 * 1024)} MB limit.");
        }

        var safeFileName = Path.GetFileName(input.FileName);
        var extension = Path.GetExtension(safeFileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            throw new BadRequestException("Unsupported file format. Only CSV, XLSX, and XLS files are allowed.");
        }

        var datasetId = Guid.NewGuid();
        await using var buffer = new MemoryStream();
        await input.FileStream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        ValidateFileSignature(buffer, extension);
        buffer.Position = 0;

        var parsed = await datasetParser.ParseAsync(buffer, extension, cancellationToken);
        if (parsed.Columns.Count == 0 || parsed.Rows.Count == 0)
        {
            throw new BadRequestException("The uploaded file must contain a header row and at least one data row.");
        }

        buffer.Position = 0;
        var storageKey = await fileStorageService.SaveAsync(
            input.WorkspaceId,
            datasetId,
            safeFileName,
            buffer,
            cancellationToken);

        var datasetName = string.IsNullOrWhiteSpace(input.DatasetName)
            ? Path.GetFileNameWithoutExtension(safeFileName)
            : input.DatasetName.Trim();

        var dataset = new Dataset
        {
            Id = datasetId,
            WorkspaceId = input.WorkspaceId,
            UploadedByUserId = input.UserId,
            Name = datasetName,
            OriginalFileName = safeFileName,
            FileExtension = extension,
            FileSizeBytes = input.FileSizeBytes,
            StorageKey = storageKey,
            Status = DatasetStatus.Validated,
            RowCount = parsed.Rows.Count,
            ColumnCount = parsed.Columns.Count,
            DuplicateRowCount = parsed.DuplicateRowCount,
            MissingValueCount = parsed.MissingValueCount,
            QualityScore = parsed.QualityScore,
            CreatedAtUtc = DateTime.UtcNow,
            Columns = parsed.Columns.Select(c => new DatasetColumn
            {
                ColumnIndex = c.ColumnIndex,
                Name = c.Name,
                NormalizedName = c.NormalizedName,
                DetectedType = c.DetectedType,
                SemanticRole = c.SemanticRole,
                NullCount = c.NullCount,
                DistinctCount = c.DistinctCount,
                SampleValuesJson = JsonSerializer.Serialize(c.SampleValues),
                IsExcluded = false
            }).ToList()
        };

        var rows = parsed.Rows.Select(r => new DatasetRow
        {
            DatasetId = datasetId,
            RowIndex = r.RowIndex,
            DataJson = JsonSerializer.Serialize(r.Values),
            IsDuplicate = r.IsDuplicate,
            HasMissingValues = r.HasMissingValues
        });

        await datasetRepository.AddAsync(dataset, cancellationToken);
        await datasetRepository.AddRowsAsync(rows, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapDetail(dataset);
    }

    public async Task<DatasetDetailDto> GetByIdAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: false, cancellationToken);

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(datasetId, workspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{datasetId}' was not found in this workspace.");

        return MapDetail(dataset);
    }

    public async Task<DatasetPreviewDto> GetPreviewAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: false, cancellationToken);

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(datasetId, workspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{datasetId}' was not found in this workspace.");

        var normalizedPage = Math.Max(1, page);
        var normalizedSize = Math.Clamp(pageSize, 5, 100);

        var (rows, totalCount) = await datasetRepository.GetPreviewRowsAsync(
            datasetId,
            normalizedPage,
            normalizedSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)normalizedSize);

        return new DatasetPreviewDto(
            dataset.Id,
            normalizedPage,
            normalizedSize,
            totalCount,
            totalPages,
            dataset.Columns.OrderBy(c => c.ColumnIndex).Select(MapColumn).ToList(),
            rows.Select(r => new DatasetPreviewRowDto(
                r.RowIndex,
                r.IsDuplicate,
                r.HasMissingValues,
                JsonSerializer.Deserialize<Dictionary<string, string?>>(r.DataJson) ?? [])).ToList());
    }

    public async Task<DatasetQualityReportDto> GetQualityReportAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: false, cancellationToken);

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(datasetId, workspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{datasetId}' was not found in this workspace.");

        var totalCells = Math.Max(1, dataset.RowCount * dataset.ColumnCount);
        var completeness = Math.Round((1.0 - (dataset.MissingValueCount / (double)totalCells)) * 100.0, 2);
        var uniqueness = dataset.RowCount == 0
            ? 100.0
            : Math.Round((1.0 - (dataset.DuplicateRowCount / (double)dataset.RowCount)) * 100.0, 2);

        var columns = dataset.Columns
            .OrderBy(c => c.ColumnIndex)
            .Select(c =>
            {
                var missingPct = dataset.RowCount == 0
                    ? 0.0
                    : Math.Round((c.NullCount / (double)dataset.RowCount) * 100.0, 2);
                return new ColumnQualityDto(
                    c.Name,
                    c.DetectedType,
                    c.SemanticRole,
                    c.NullCount,
                    missingPct,
                    c.DistinctCount);
            })
            .ToList();

        var recommendations = BuildRecommendations(dataset, columns);

        return new DatasetQualityReportDto(
            dataset.Id,
            dataset.Name,
            dataset.RowCount,
            dataset.ColumnCount,
            dataset.RowCount * dataset.ColumnCount,
            dataset.MissingValueCount,
            dataset.DuplicateRowCount,
            completeness,
            uniqueness,
            dataset.QualityScore,
            columns,
            recommendations);
    }

    public async Task<DatasetDetailDto> UpdateColumnsAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        UpdateDatasetColumnsRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: true, cancellationToken);

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(datasetId, workspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{datasetId}' was not found in this workspace.");

        var columnMap = dataset.Columns.ToDictionary(c => c.Id);
        foreach (var item in request.Columns)
        {
            if (columnMap.TryGetValue(item.ColumnId, out var column))
            {
                column.DetectedType = item.DetectedType;
                column.SemanticRole = item.SemanticRole;
                column.IsExcluded = item.IsExcluded;
                column.UpdatedAtUtc = DateTime.UtcNow;
            }
        }

        dataset.UpdatedAtUtc = DateTime.UtcNow;
        datasetRepository.Update(dataset);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapDetail(dataset);
    }

    public async Task<DatasetDetailDto> ConfirmImportAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        ConfirmDatasetImportRequest request,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: true, cancellationToken);

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(datasetId, workspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{datasetId}' was not found in this workspace.");

        var initialRowCount = dataset.RowCount;
        var duplicatesRemoved = 0;

        if (request.RemoveDuplicates && dataset.DuplicateRowCount > 0)
        {
            duplicatesRemoved = await datasetRepository.DeleteDuplicateRowsAsync(dataset.Id, cancellationToken);
            dataset.RowCount = Math.Max(0, dataset.RowCount - duplicatesRemoved);
            dataset.DuplicateRowCount = 0;

            var totalCells = Math.Max(1, dataset.RowCount * dataset.ColumnCount);
            var completeness = 1.0 - (dataset.MissingValueCount / (double)totalCells);
            dataset.QualityScore = Math.Round(Math.Clamp(completeness * 100.0, 0.0, 100.0), 1);
        }

        var job = new DatasetImportJob
        {
            DatasetId = dataset.Id,
            WorkspaceId = workspaceId,
            TriggeredByUserId = userId,
            Status = ImportJobStatus.Completed,
            RowsProcessed = initialRowCount,
            RowsImported = dataset.RowCount,
            DuplicatesSkipped = duplicatesRemoved,
            StartedAtUtc = DateTime.UtcNow,
            CompletedAtUtc = DateTime.UtcNow
        };

        dataset.Status = DatasetStatus.Imported;
        dataset.ImportedAtUtc = DateTime.UtcNow;
        dataset.UpdatedAtUtc = DateTime.UtcNow;

        await datasetRepository.AddImportJobAsync(job, cancellationToken);
        datasetRepository.Update(dataset);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (dataset.ImportJobs.All(j => j.Id != job.Id))
        {
            dataset.ImportJobs.Add(job);
        }

        return MapDetail(dataset);
    }

    public async Task DeleteAsync(
        Guid datasetId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await EnsureWorkspaceAccessAsync(workspaceId, userId, requireWrite: true, cancellationToken);

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(datasetId, workspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{datasetId}' was not found in this workspace.");

        var storageKey = dataset.StorageKey;
        datasetRepository.Remove(dataset);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await fileStorageService.DeleteIfExistsAsync(storageKey, cancellationToken);
    }

    private async Task EnsureWorkspaceAccessAsync(
        Guid workspaceId,
        Guid userId,
        bool requireWrite,
        CancellationToken cancellationToken)
    {
        var workspace = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        if (!requireWrite)
        {
            return;
        }

        var membership = workspace.Members.FirstOrDefault(m => m.UserId == userId);
        if (membership is null || membership.Role == WorkspaceRole.Viewer)
        {
            throw new ForbiddenException("Viewers have read-only access and cannot modify datasets.");
        }
    }

    private static void ValidateFileSignature(Stream stream, string extension)
    {
        Span<byte> header = stackalloc byte[8];
        var bytesRead = stream.Read(header);

        if (extension == ".xlsx")
        {
            // XLSX files are ZIP archives starting with PK\x03\x04
            if (bytesRead < 4 || header[0] != 0x50 || header[1] != 0x4B || header[2] != 0x03 || header[3] != 0x04)
            {
                throw new BadRequestException("Invalid XLSX file signature.");
            }
        }
        else if (extension == ".xls")
        {
            // Legacy XLS OLE2 compound document header: D0 CF 11 E0 A1 B1 1A E1
            if (bytesRead < 4 || header[0] != 0xD0 || header[1] != 0xCF || header[2] != 0x11 || header[3] != 0xE0)
            {
                throw new BadRequestException("Invalid XLS file signature.");
            }
        }
        else if (extension == ".csv")
        {
            // Reject binary payloads containing NUL bytes
            for (var i = 0; i < bytesRead; i++)
            {
                if (header[i] == 0x00)
                {
                    throw new BadRequestException("Invalid CSV file content.");
                }
            }
        }
    }

    private static List<string> BuildRecommendations(Dataset dataset, List<ColumnQualityDto> columns)
    {
        var list = new List<string>();

        if (dataset.DuplicateRowCount > 0)
        {
            list.Add($"Found {dataset.DuplicateRowCount} duplicate row(s). Enable 'Remove duplicate rows' when confirming import.");
        }

        foreach (var col in columns.Where(c => c.NullCount > 0))
        {
            list.Add($"Column '{col.Name}' has {col.NullCount} missing value(s) ({col.MissingPercentage}%).");
        }

        var hasDate = columns.Any(c => c.DetectedType == ColumnDataType.Date);
        if (!hasDate)
        {
            list.Add("No Date column was automatically detected. Map a date column manually for time-series analytics and forecasting.");
        }

        var hasRevenue = columns.Any(c => c.SemanticRole == ColumnSemanticRole.Revenue);
        if (!hasRevenue)
        {
            list.Add("Map a numeric column to the 'Revenue' role to power dashboard KPI calculations.");
        }

        if (list.Count == 0)
        {
            list.Add("Dataset schema and quality look great and are ready for import.");
        }

        return list;
    }

    private static DatasetSummaryDto MapSummary(Dataset d) =>
        new(
            d.Id,
            d.WorkspaceId,
            d.Name,
            d.OriginalFileName,
            d.FileExtension,
            d.FileSizeBytes,
            d.Status,
            d.RowCount,
            d.ColumnCount,
            d.DuplicateRowCount,
            d.MissingValueCount,
            d.QualityScore,
            d.ImportedAtUtc,
            d.CreatedAtUtc);

    private static DatasetColumnDto MapColumn(DatasetColumn c) =>
        new(
            c.Id,
            c.ColumnIndex,
            c.Name,
            c.NormalizedName,
            c.DetectedType,
            c.SemanticRole,
            c.NullCount,
            c.DistinctCount,
            JsonSerializer.Deserialize<List<string>>(c.SampleValuesJson) ?? [],
            c.IsExcluded);

    private static DatasetDetailDto MapDetail(Dataset d) =>
        new(
            d.Id,
            d.WorkspaceId,
            d.Name,
            d.OriginalFileName,
            d.FileExtension,
            d.FileSizeBytes,
            d.Status,
            d.RowCount,
            d.ColumnCount,
            d.DuplicateRowCount,
            d.MissingValueCount,
            d.QualityScore,
            d.ImportedAtUtc,
            d.CreatedAtUtc,
            d.Columns.OrderBy(c => c.ColumnIndex).Select(MapColumn).ToList(),
            d.ImportJobs
                .OrderByDescending(j => j.StartedAtUtc)
                .Select(j => new DatasetImportJobDto(
                    j.Id,
                    j.Status,
                    j.RowsProcessed,
                    j.RowsImported,
                    j.DuplicatesSkipped,
                    j.ErrorMessage,
                    j.StartedAtUtc,
                    j.CompletedAtUtc))
                .ToList());
}
