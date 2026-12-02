namespace InsightFlow.Application.DTOs.Analytics;

public sealed record AnalyticsQuery(
    Guid WorkspaceId,
    Guid? DatasetId = null,
    DateOnly? StartDate = null,
    DateOnly? EndDate = null,
    int TopN = 10);

public sealed record KpiMetricsDto(
    decimal TotalRevenue,
    decimal TotalProfit,
    decimal TotalCost,
    int TotalOrders,
    decimal TotalQuantity,
    decimal AverageOrderValue,
    decimal ProfitMarginPercent,
    decimal? RevenueGrowthPercent,
    decimal? ProfitGrowthPercent,
    decimal? OrdersGrowthPercent);

public sealed record MonthlyTrendPointDto(
    string MonthKey,
    string Label,
    decimal Revenue,
    decimal Profit,
    decimal Cost,
    int Orders,
    decimal ProfitMarginPercent);

public sealed record CategoryPerformanceDto(
    string Category,
    decimal Revenue,
    decimal Profit,
    int Orders,
    decimal RevenueSharePercent);

public sealed record RegionPerformanceDto(
    string Region,
    decimal Revenue,
    decimal Profit,
    int Orders,
    decimal ProfitMarginPercent);

public sealed record ProductPerformanceDto(
    string Product,
    string Category,
    decimal Revenue,
    decimal Profit,
    decimal Quantity,
    int Orders,
    decimal ProfitMarginPercent);

public sealed record DatasetCapabilitiesDto(
    bool HasDateColumn,
    bool HasRevenueColumn,
    bool HasProfitColumn,
    bool HasCostColumn,
    bool HasCategoryColumn,
    bool HasRegionColumn,
    bool HasProductColumn,
    DateOnly? DateMin,
    DateOnly? DateMax);

public sealed record AnalyticsDatasetOptionDto(
    Guid Id,
    string Name,
    int RowCount,
    DateTime? ImportedAtUtc);

public sealed record AnalyticsOverviewDto(
    bool HasImportedDatasets,
    IReadOnlyList<AnalyticsDatasetOptionDto> AvailableDatasets,
    Guid? DatasetId,
    string? DatasetName,
    int FilteredRowCount,
    int TotalDatasetRowCount,
    DateOnly? AppliedStartDate,
    DateOnly? AppliedEndDate,
    DatasetCapabilitiesDto Capabilities,
    KpiMetricsDto Kpis,
    IReadOnlyList<MonthlyTrendPointDto> MonthlyTrends,
    IReadOnlyList<CategoryPerformanceDto> Categories,
    IReadOnlyList<RegionPerformanceDto> Regions,
    IReadOnlyList<ProductPerformanceDto> TopProducts);

public sealed record PeriodCompareRequest(
    Guid WorkspaceId,
    Guid? DatasetId,
    DateOnly PeriodAStart,
    DateOnly PeriodAEnd,
    DateOnly PeriodBStart,
    DateOnly PeriodBEnd);

public sealed record PeriodCompareResultDto(
    Guid DatasetId,
    string DatasetName,
    string PeriodALabel,
    string PeriodBLabel,
    KpiMetricsDto PeriodA,
    KpiMetricsDto PeriodB,
    decimal? RevenueDeltaPercent,
    decimal? ProfitDeltaPercent,
    decimal? OrdersDeltaPercent,
    decimal? AovDeltaPercent,
    decimal MarginDeltaPoints);
