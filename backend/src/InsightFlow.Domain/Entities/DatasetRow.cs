namespace InsightFlow.Domain.Entities;

public class DatasetRow
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DatasetId { get; set; }
    public int RowIndex { get; set; }
    public string DataJson { get; set; } = "{}";
    public bool IsDuplicate { get; set; }
    public bool HasMissingValues { get; set; }

    public Dataset Dataset { get; set; } = null!;
}
