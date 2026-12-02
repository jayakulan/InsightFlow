using System.Globalization;
using System.Text.Json;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed class AnalyticsService(
    IDatasetRepository datasetRepository,
    IWorkspaceRepository workspaceRepository) : IAnalyticsService
{
    public async Task<AnalyticsOverviewDto> GetOverviewAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadDatasetContextAsync(query.WorkspaceId, query.DatasetId, userId, cancellationToken);
        if (context is null)
        {
            return EmptyOverview();
        }

        var (availableOptions, dataset, schema, records) = context.Value;
        var filtered = FilterByDate(records, query.StartDate, query.EndDate);
        var capabilities = BuildCapabilities(schema, records);

        var trends = BuildMonthlyTrends(filtered);
        var kpis = BuildKpiMetrics(filtered, trends);
        var categories = BuildCategories(filtered);
        var regions = BuildRegions(filtered);
        var products = BuildTopProducts(filtered, Math.Clamp(query.TopN, 1, 50));

        return new AnalyticsOverviewDto(
            true,
            availableOptions,
            dataset.Id,
            dataset.Name,
            filtered.Count,
            records.Count,
            query.StartDate ?? capabilities.DateMin,
            query.EndDate ?? capabilities.DateMax,
            capabilities,
            kpis,
            trends,
            categories,
            regions,
            products);
    }

    public async Task<IReadOnlyList<MonthlyTrendPointDto>> GetMonthlyTrendsAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadDatasetContextAsync(query.WorkspaceId, query.DatasetId, userId, cancellationToken);
        if (context is null) return [];

        var filtered = FilterByDate(context.Value.Records, query.StartDate, query.EndDate);
        return BuildMonthlyTrends(filtered);
    }

    public async Task<IReadOnlyList<ProductPerformanceDto>> GetTopProductsAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadDatasetContextAsync(query.WorkspaceId, query.DatasetId, userId, cancellationToken);
        if (context is null) return [];

        var filtered = FilterByDate(context.Value.Records, query.StartDate, query.EndDate);
        return BuildTopProducts(filtered, Math.Clamp(query.TopN, 1, 50));
    }

    public async Task<IReadOnlyList<RegionPerformanceDto>> GetRegionPerformanceAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadDatasetContextAsync(query.WorkspaceId, query.DatasetId, userId, cancellationToken);
        if (context is null) return [];

        var filtered = FilterByDate(context.Value.Records, query.StartDate, query.EndDate);
        return BuildRegions(filtered);
    }

    public async Task<IReadOnlyList<CategoryPerformanceDto>> GetCategoryPerformanceAsync(
        AnalyticsQuery query,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadDatasetContextAsync(query.WorkspaceId, query.DatasetId, userId, cancellationToken);
        if (context is null) return [];

        var filtered = FilterByDate(context.Value.Records, query.StartDate, query.EndDate);
        return BuildCategories(filtered);
    }

    public async Task<PeriodCompareResultDto> ComparePeriodsAsync(
        PeriodCompareRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var context = await LoadDatasetContextAsync(request.WorkspaceId, request.DatasetId, userId, cancellationToken)
            ?? throw new NotFoundException("No imported datasets found in this workspace to compare.");

        var (_, dataset, _, records) = context;

        var periodARecords = FilterByDate(records, request.PeriodAStart, request.PeriodAEnd);
        var periodBRecords = FilterByDate(records, request.PeriodBStart, request.PeriodBEnd);

        var kpiA = BuildKpiMetrics(periodARecords, BuildMonthlyTrends(periodARecords));
        var kpiB = BuildKpiMetrics(periodBRecords, BuildMonthlyTrends(periodBRecords));

        return new PeriodCompareResultDto(
            dataset.Id,
            dataset.Name,
            $"{request.PeriodAStart:yyyy-MM-dd} to {request.PeriodAEnd:yyyy-MM-dd}",
            $"{request.PeriodBStart:yyyy-MM-dd} to {request.PeriodBEnd:yyyy-MM-dd}",
            kpiA,
            kpiB,
            CalculateDeltaPercent(kpiB.TotalRevenue, kpiA.TotalRevenue),
            CalculateDeltaPercent(kpiB.TotalProfit, kpiA.TotalProfit),
            CalculateDeltaPercent(kpiB.TotalOrders, kpiA.TotalOrders),
            CalculateDeltaPercent(kpiB.AverageOrderValue, kpiA.AverageOrderValue),
            Math.Round(kpiB.ProfitMarginPercent - kpiA.ProfitMarginPercent, 1));
    }

    private async Task<(
        IReadOnlyList<AnalyticsDatasetOptionDto> AvailableOptions,
        Dataset Dataset,
        ResolvedSchema Schema,
        List<NormalizedRecord> Records)?> LoadDatasetContextAsync(
        Guid workspaceId,
        Guid? requestedDatasetId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var importedDatasets = await datasetRepository.GetImportedByWorkspaceAsync(workspaceId, cancellationToken);
        if (importedDatasets.Count == 0)
        {
            if (requestedDatasetId.HasValue)
            {
                throw new NotFoundException("The requested dataset was not found or has not been imported yet.");
            }
            return null;
        }

        var options = importedDatasets
            .Select(d => new AnalyticsDatasetOptionDto(d.Id, d.Name, d.RowCount, d.ImportedAtUtc))
            .ToList();

        var selectedDataset = requestedDatasetId.HasValue
            ? importedDatasets.FirstOrDefault(d => d.Id == requestedDatasetId.Value)
                ?? throw new NotFoundException($"Imported dataset '{requestedDatasetId}' was not found in this workspace.")
            : importedDatasets[0];

        var rows = await datasetRepository.GetAllRowsAsync(selectedDataset.Id, cancellationToken);
        var schema = ResolveSchema(selectedDataset.Columns);
        var records = ParseRecords(rows, schema);

        return (options, selectedDataset, schema, records);
    }

    private static ResolvedSchema ResolveSchema(ICollection<DatasetColumn> columns)
    {
        var active = columns.Where(c => !c.IsExcluded).OrderBy(c => c.ColumnIndex).ToList();

        string? FindByRole(ColumnSemanticRole role, params string[] fallbackNames)
        {
            var byRole = active.FirstOrDefault(c => c.SemanticRole == role);
            if (byRole is not null) return byRole.Name;

            var byName = active.FirstOrDefault(c =>
                fallbackNames.Any(n => c.NormalizedName.Equals(n, StringComparison.OrdinalIgnoreCase)));
            return byName?.Name;
        }

        var dateCol = FindByRole(ColumnSemanticRole.OrderDate, "order_date", "orderdate", "date", "sale_date")
            ?? active.FirstOrDefault(c => c.DetectedType == ColumnDataType.Date)?.Name;

        return new ResolvedSchema(
            OrderIdCol: FindByRole(ColumnSemanticRole.OrderId, "order_id", "orderid", "transaction_id"),
            DateCol: dateCol,
            ProductCol: FindByRole(ColumnSemanticRole.Product, "product", "product_name", "item"),
            CategoryCol: FindByRole(ColumnSemanticRole.Category, "category", "product_category", "department"),
            RegionCol: FindByRole(ColumnSemanticRole.Region, "region", "country", "territory", "state"),
            QuantityCol: FindByRole(ColumnSemanticRole.Quantity, "quantity", "qty", "units"),
            UnitPriceCol: FindByRole(ColumnSemanticRole.UnitPrice, "unit_price", "unitprice", "price"),
            RevenueCol: FindByRole(ColumnSemanticRole.Revenue, "revenue", "sales", "total_sales", "amount"),
            CostCol: FindByRole(ColumnSemanticRole.Cost, "cost", "cogs", "total_cost"),
            ProfitCol: FindByRole(ColumnSemanticRole.Profit, "profit", "net_profit", "gross_profit"));
    }

    private static List<NormalizedRecord> ParseRecords(IReadOnlyList<DatasetRow> rows, ResolvedSchema schema)
    {
        var records = new List<NormalizedRecord>(rows.Count);

        foreach (var row in rows)
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, string?>>(row.DataJson);
            if (dict is null) continue;

            var quantity = TryGetDecimal(dict, schema.QuantityCol) ?? 0m;
            var unitPrice = TryGetDecimal(dict, schema.UnitPriceCol) ?? 0m;
            var cost = TryGetDecimal(dict, schema.CostCol) ?? 0m;

            var revenue = TryGetDecimal(dict, schema.RevenueCol)
                ?? (schema.UnitPriceCol is not null && schema.QuantityCol is not null
                    ? unitPrice * quantity
                    : 0m);

            var profit = TryGetDecimal(dict, schema.ProfitCol)
                ?? (schema.CostCol is not null ? revenue - cost : 0m);

            var date = TryGetDate(dict, schema.DateCol);
            var orderId = TryGetString(dict, schema.OrderIdCol);
            var product = TryGetString(dict, schema.ProductCol) ?? "Unspecified Product";
            var category = TryGetString(dict, schema.CategoryCol) ?? "Uncategorized";
            var region = TryGetString(dict, schema.RegionCol) ?? "Unspecified";

            records.Add(new NormalizedRecord(
                RowIndex: row.RowIndex,
                OrderId: orderId,
                Date: date,
                Product: product,
                Category: category,
                Region: region,
                Quantity: quantity,
                Revenue: revenue,
                Cost: cost,
                Profit: profit));
        }

        return records;
    }

    private static List<NormalizedRecord> FilterByDate(
        List<NormalizedRecord> records,
        DateOnly? startDate,
        DateOnly? endDate)
    {
        if (!startDate.HasValue && !endDate.HasValue)
        {
            return records;
        }

        return records.Where(r =>
        {
            if (!r.Date.HasValue) return false;
            if (startDate.HasValue && r.Date.Value < startDate.Value) return false;
            if (endDate.HasValue && r.Date.Value > endDate.Value) return false;
            return true;
        }).ToList();
    }

    private static DatasetCapabilitiesDto BuildCapabilities(ResolvedSchema schema, List<NormalizedRecord> records)
    {
        var dates = records.Where(r => r.Date.HasValue).Select(r => r.Date!.Value).ToList();
        return new DatasetCapabilitiesDto(
            HasDateColumn: schema.DateCol is not null,
            HasRevenueColumn: schema.RevenueCol is not null || (schema.UnitPriceCol is not null && schema.QuantityCol is not null),
            HasProfitColumn: schema.ProfitCol is not null || schema.CostCol is not null,
            HasCostColumn: schema.CostCol is not null,
            HasCategoryColumn: schema.CategoryCol is not null,
            HasRegionColumn: schema.RegionCol is not null,
            HasProductColumn: schema.ProductCol is not null,
            DateMin: dates.Count > 0 ? dates.Min() : null,
            DateMax: dates.Count > 0 ? dates.Max() : null);
    }

    private static KpiMetricsDto BuildKpiMetrics(
        List<NormalizedRecord> records,
        List<MonthlyTrendPointDto> trends)
    {
        var totalRevenue = Math.Round(records.Sum(r => r.Revenue), 2);
        var totalProfit = Math.Round(records.Sum(r => r.Profit), 2);
        var totalCost = Math.Round(records.Sum(r => r.Cost), 2);
        var totalQuantity = Math.Round(records.Sum(r => r.Quantity), 2);
        var totalOrders = CountOrders(records);

        var aov = totalOrders > 0 ? Math.Round(totalRevenue / totalOrders, 2) : 0m;
        var margin = totalRevenue > 0 ? Math.Round((totalProfit / totalRevenue) * 100m, 1) : 0m;

        decimal? revGrowth = null;
        decimal? profitGrowth = null;
        decimal? ordersGrowth = null;

        if (trends.Count >= 2)
        {
            var prev = trends[^2];
            var curr = trends[^1];
            revGrowth = CalculateDeltaPercent(curr.Revenue, prev.Revenue);
            profitGrowth = CalculateDeltaPercent(curr.Profit, prev.Profit);
            ordersGrowth = CalculateDeltaPercent(curr.Orders, prev.Orders);
        }

        return new KpiMetricsDto(
            totalRevenue,
            totalProfit,
            totalCost,
            totalOrders,
            totalQuantity,
            aov,
            margin,
            revGrowth,
            profitGrowth,
            ordersGrowth);
    }

    private static List<MonthlyTrendPointDto> BuildMonthlyTrends(List<NormalizedRecord> records)
    {
        return records
            .Where(r => r.Date.HasValue)
            .GroupBy(r => new { r.Date!.Value.Year, r.Date!.Value.Month })
            .OrderBy(g => g.Key.Year)
            .ThenBy(g => g.Key.Month)
            .Select(g =>
            {
                var items = g.ToList();
                var rev = Math.Round(items.Sum(i => i.Revenue), 2);
                var prof = Math.Round(items.Sum(i => i.Profit), 2);
                var cost = Math.Round(items.Sum(i => i.Cost), 2);
                var orders = CountOrders(items);
                var margin = rev > 0 ? Math.Round((prof / rev) * 100m, 1) : 0m;
                var dt = new DateOnly(g.Key.Year, g.Key.Month, 1);

                return new MonthlyTrendPointDto(
                    dt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    dt.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                    rev,
                    prof,
                    cost,
                    orders,
                    margin);
            })
            .ToList();
    }

    private static List<CategoryPerformanceDto> BuildCategories(List<NormalizedRecord> records)
    {
        var totalRevenue = records.Sum(r => r.Revenue);
        return records
            .GroupBy(r => r.Category, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var items = g.ToList();
                var rev = Math.Round(items.Sum(i => i.Revenue), 2);
                var prof = Math.Round(items.Sum(i => i.Profit), 2);
                var share = totalRevenue > 0 ? Math.Round((rev / totalRevenue) * 100m, 1) : 0m;
                return new CategoryPerformanceDto(items[0].Category, rev, prof, CountOrders(items), share);
            })
            .OrderByDescending(c => c.Revenue)
            .ToList();
    }

    private static List<RegionPerformanceDto> BuildRegions(List<NormalizedRecord> records)
    {
        return records
            .GroupBy(r => r.Region, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var items = g.ToList();
                var rev = Math.Round(items.Sum(i => i.Revenue), 2);
                var prof = Math.Round(items.Sum(i => i.Profit), 2);
                var margin = rev > 0 ? Math.Round((prof / rev) * 100m, 1) : 0m;
                return new RegionPerformanceDto(items[0].Region, rev, prof, CountOrders(items), margin);
            })
            .OrderByDescending(r => r.Revenue)
            .ToList();
    }

    private static List<ProductPerformanceDto> BuildTopProducts(List<NormalizedRecord> records, int topN)
    {
        return records
            .GroupBy(r => r.Product, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var items = g.ToList();
                var rev = Math.Round(items.Sum(i => i.Revenue), 2);
                var prof = Math.Round(items.Sum(i => i.Profit), 2);
                var qty = Math.Round(items.Sum(i => i.Quantity), 2);
                var margin = rev > 0 ? Math.Round((prof / rev) * 100m, 1) : 0m;
                var category = items
                    .GroupBy(i => i.Category, StringComparer.OrdinalIgnoreCase)
                    .OrderByDescending(c => c.Count())
                    .First().Key;

                return new ProductPerformanceDto(items[0].Product, category, rev, prof, qty, CountOrders(items), margin);
            })
            .OrderByDescending(p => p.Revenue)
            .Take(topN)
            .ToList();
    }

    private static int CountOrders(List<NormalizedRecord> records)
    {
        var distinctOrderIds = records
            .Where(r => !string.IsNullOrWhiteSpace(r.OrderId))
            .Select(r => r.OrderId!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        return distinctOrderIds > 0 ? distinctOrderIds : records.Count;
    }

    private static decimal? CalculateDeltaPercent(decimal current, decimal previous)
    {
        if (previous == 0m) return null;
        return Math.Round(((current - previous) / Math.Abs(previous)) * 100m, 1);
    }

    private static string? TryGetString(Dictionary<string, string?> dict, string? columnName)
    {
        if (columnName is null || !dict.TryGetValue(columnName, out var val) || string.IsNullOrWhiteSpace(val))
        {
            return null;
        }
        return val.Trim();
    }

    private static decimal? TryGetDecimal(Dictionary<string, string?> dict, string? columnName)
    {
        var raw = TryGetString(dict, columnName);
        if (raw is null) return null;

        var cleaned = raw.Replace("$", "").Replace("€", "").Replace("£", "").Replace(",", "").Trim();
        return decimal.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private static DateOnly? TryGetDate(Dictionary<string, string?> dict, string? columnName)
    {
        var raw = TryGetString(dict, columnName);
        if (raw is null) return null;

        if (DateOnly.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateOnly))
        {
            return dateOnly;
        }

        if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dateTime))
        {
            return DateOnly.FromDateTime(dateTime);
        }

        return null;
    }

    private static AnalyticsOverviewDto EmptyOverview() =>
        new(
            HasImportedDatasets: false,
            AvailableDatasets: [],
            DatasetId: null,
            DatasetName: null,
            FilteredRowCount: 0,
            TotalDatasetRowCount: 0,
            AppliedStartDate: null,
            AppliedEndDate: null,
            Capabilities: new DatasetCapabilitiesDto(false, false, false, false, false, false, false, null, null),
            Kpis: new KpiMetricsDto(0, 0, 0, 0, 0, 0, 0, null, null, null),
            MonthlyTrends: [],
            Categories: [],
            Regions: [],
            TopProducts: []);

    private sealed record ResolvedSchema(
        string? OrderIdCol,
        string? DateCol,
        string? ProductCol,
        string? CategoryCol,
        string? RegionCol,
        string? QuantityCol,
        string? UnitPriceCol,
        string? RevenueCol,
        string? CostCol,
        string? ProfitCol);

    private sealed record NormalizedRecord(
        int RowIndex,
        string? OrderId,
        DateOnly? Date,
        string Product,
        string Category,
        string Region,
        decimal Quantity,
        decimal Revenue,
        decimal Cost,
        decimal Profit);
}
