using InsightFlow.Domain.Enums;

namespace InsightFlow.Domain.Entities;

public class AnomalyEvent : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid DatasetId { get; set; }
    public string Metric { get; set; } = string.Empty;
    public string AnomalyType { get; set; } = string.Empty;
    public AnomalySeverity Severity { get; set; } = AnomalySeverity.Medium;
    public string Period { get; set; } = string.Empty;
    public decimal ActualValue { get; set; }
    public decimal ExpectedValue { get; set; }
    public decimal DeviationPercent { get; set; }
    public string Detector { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;

    public Workspace Workspace { get; set; } = null!;
    public Dataset Dataset { get; set; } = null!;
}
