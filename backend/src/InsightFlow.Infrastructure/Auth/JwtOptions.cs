namespace InsightFlow.Infrastructure.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "InsightFlow.API";
    public string Audience { get; set; } = "InsightFlow.Client";
    public int ExpirationMinutes { get; set; } = 60;
}
