using InsightFlow.Application.DTOs.Analytics;

namespace InsightFlow.Application.Interfaces;

public interface IAnalyticsService
{
    Task<AnalyticsOverviewDto> GetOverviewAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyTrendPointDto>> GetMonthlyTrendsAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductPerformanceDto>> GetTopProductsAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RegionPerformanceDto>> GetRegionPerformanceAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryPerformanceDto>> GetCategoryPerformanceAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<PeriodCompareResultDto> ComparePeriodsAsync(
        PeriodCompareRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);
}
