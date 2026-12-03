using InsightFlow.Domain.Enums;

namespace InsightFlow.Domain.Entities;

public class ReportJob : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid DatasetId { get; set; }
    public Guid RequestedByUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public ReportJobStatus Status { get; set; } = ReportJobStatus.Pending;
    public int ProgressPercent { get; set; }
    public string? ProgressMessage { get; set; }
    public string? ExecutiveSummary { get; set; }
    public string? RecommendationsJson { get; set; }
    public string? PdfStorageKey { get; set; }
    public string? ExcelStorageKey { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public Workspace Workspace { get; set; } = null!;
    public Dataset Dataset { get; set; } = null!;
}
