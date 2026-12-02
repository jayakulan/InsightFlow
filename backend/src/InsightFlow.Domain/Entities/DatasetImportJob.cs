using InsightFlow.Domain.Enums;

namespace InsightFlow.Domain.Entities;

public class DatasetImportJob : BaseEntity
{
    public Guid DatasetId { get; set; }
    public Guid WorkspaceId { get; set; }
    public Guid TriggeredByUserId { get; set; }
    public ImportJobStatus Status { get; set; } = ImportJobStatus.Pending;
    public int RowsProcessed { get; set; }
    public int RowsImported { get; set; }
    public int DuplicatesSkipped { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }

    public Dataset Dataset { get; set; } = null!;
}
