namespace InsightFlow.Domain.Entities;

public class ForecastRun : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid DatasetId { get; set; }
    public string Metric { get; set; } = "Revenue";
    public int HorizonMonths { get; set; }
    public string ModelUsed { get; set; } = string.Empty;
    public string Engine { get; set; } = string.Empty;
    public int TrainSize { get; set; }
    public int TestSize { get; set; }
    public decimal Mae { get; set; }
    public decimal Rmse { get; set; }
    public decimal? Mape { get; set; }
    public string HistoricalJson { get; set; } = "[]";
    public string PredictionsJson { get; set; } = "[]";
    public string Disclaimer { get; set; } = string.Empty;

    public Workspace Workspace { get; set; } = null!;
    public Dataset Dataset { get; set; } = null!;
}
