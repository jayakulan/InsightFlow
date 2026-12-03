namespace InsightFlow.Infrastructure.ExternalServices;

public sealed class MlServiceOptions
{
    public const string SectionName = "MlService";

    public string BaseUrl { get; set; } = "http://localhost:8000";
}
