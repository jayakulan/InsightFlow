using InsightFlow.Domain.Enums;

namespace InsightFlow.Domain.Entities;

public class DatasetColumn : BaseEntity
{
    public Guid DatasetId { get; set; }
    public int ColumnIndex { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
    public ColumnDataType DetectedType { get; set; } = ColumnDataType.Text;
    public ColumnSemanticRole SemanticRole { get; set; } = ColumnSemanticRole.None;
    public int NullCount { get; set; }
    public int DistinctCount { get; set; }
    public string SampleValuesJson { get; set; } = "[]";
    public bool IsExcluded { get; set; }

    public Dataset Dataset { get; set; } = null!;
}
