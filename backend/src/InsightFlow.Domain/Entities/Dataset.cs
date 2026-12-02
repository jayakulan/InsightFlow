using InsightFlow.Domain.Enums;

namespace InsightFlow.Domain.Entities;

public class Dataset : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string FileExtension { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public DatasetStatus Status { get; set; } = DatasetStatus.Uploaded;

    public int RowCount { get; set; }
    public int ColumnCount { get; set; }
    public int DuplicateRowCount { get; set; }
    public int MissingValueCount { get; set; }
    public double QualityScore { get; set; }
    public DateTime? ImportedAtUtc { get; set; }

    public Workspace Workspace { get; set; } = null!;
    public ApplicationUser UploadedByUser { get; set; } = null!;
    public ICollection<DatasetColumn> Columns { get; set; } = new List<DatasetColumn>();
    public ICollection<DatasetRow> Rows { get; set; } = new List<DatasetRow>();
    public ICollection<DatasetImportJob> ImportJobs { get; set; } = new List<DatasetImportJob>();
}
