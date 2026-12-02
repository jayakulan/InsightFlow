using System.Text.Json;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.Services;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;
using Moq;
using Xunit;

namespace InsightFlow.UnitTests;

public class AnalyticsServiceTests
{
    [Fact]
    public async Task GetOverviewAsync_ReturnsEmptyOverview_WhenNoImportedDatasetsExist()
    {
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var workspaceRepo = CreateWorkspaceRepoMock(workspaceId, userId);
        var datasetRepo = new Mock<IDatasetRepository>();
        datasetRepo.Setup(r => r.GetImportedByWorkspaceAsync(workspaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var sut = new AnalyticsService(datasetRepo.Object, workspaceRepo.Object);
        var result = await sut.GetOverviewAsync(new AnalyticsQuery(workspaceId), userId);

        Assert.False(result.HasImportedDatasets);
        Assert.Equal(0m, result.Kpis.TotalRevenue);
        Assert.Empty(result.MonthlyTrends);
    }

    [Fact]
    public async Task GetOverviewAsync_ComputesKpisTrendsBreakdownsAndDateFilter_FromMappedColumns()
    {
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var datasetId = Guid.NewGuid();

        // Use custom column names mapped via SemanticRole to verify schema flexibility
        var dataset = new Dataset
        {
            Id = datasetId,
            WorkspaceId = workspaceId,
            Name = "Custom Schema Sales",
            Status = DatasetStatus.Imported,
            RowCount = 3,
            Columns =
            [
                new DatasetColumn { ColumnIndex = 0, Name = "TxnId", NormalizedName = "txnid", SemanticRole = ColumnSemanticRole.OrderId },
                new DatasetColumn { ColumnIndex = 1, Name = "TxnDate", NormalizedName = "txndate", DetectedType = ColumnDataType.Date, SemanticRole = ColumnSemanticRole.OrderDate },
                new DatasetColumn { ColumnIndex = 2, Name = "Item", NormalizedName = "item", SemanticRole = ColumnSemanticRole.Product },
                new DatasetColumn { ColumnIndex = 3, Name = "Dept", NormalizedName = "dept", SemanticRole = ColumnSemanticRole.Category },
                new DatasetColumn { ColumnIndex = 4, Name = "Market", NormalizedName = "market", SemanticRole = ColumnSemanticRole.Region },
                new DatasetColumn { ColumnIndex = 5, Name = "Qty", NormalizedName = "qty", DetectedType = ColumnDataType.Numeric, SemanticRole = ColumnSemanticRole.Quantity },
                new DatasetColumn { ColumnIndex = 6, Name = "PriceEach", NormalizedName = "priceeach", DetectedType = ColumnDataType.Numeric, SemanticRole = ColumnSemanticRole.UnitPrice },
                new DatasetColumn { ColumnIndex = 7, Name = "Expense", NormalizedName = "expense", DetectedType = ColumnDataType.Numeric, SemanticRole = ColumnSemanticRole.Cost }
            ]
        };

        var rows = new List<DatasetRow>
        {
            MakeRow(datasetId, 1, new() { ["TxnId"] = "T1", ["TxnDate"] = "2026-01-10", ["Item"] = "Laptop", ["Dept"] = "Tech", ["Market"] = "NA", ["Qty"] = "2", ["PriceEach"] = "$1,000", ["Expense"] = "1200" }),
            MakeRow(datasetId, 2, new() { ["TxnId"] = "T2", ["TxnDate"] = "2026-02-12", ["Item"] = "Chair", ["Dept"] = "Office", ["Market"] = "EU", ["Qty"] = "4", ["PriceEach"] = "250", ["Expense"] = "600" }),
            MakeRow(datasetId, 3, new() { ["TxnId"] = "T3", ["TxnDate"] = "2026-02-20", ["Item"] = "Laptop", ["Dept"] = "Tech", ["Market"] = "NA", ["Qty"] = "1", ["PriceEach"] = "1000", ["Expense"] = "600" })
        };

        var workspaceRepo = CreateWorkspaceRepoMock(workspaceId, userId);
        var datasetRepo = new Mock<IDatasetRepository>();
        datasetRepo.Setup(r => r.GetImportedByWorkspaceAsync(workspaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([dataset]);
        datasetRepo.Setup(r => r.GetAllRowsAsync(datasetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

        var sut = new AnalyticsService(datasetRepo.Object, workspaceRepo.Object);

        // Full dataset
        var full = await sut.GetOverviewAsync(new AnalyticsQuery(workspaceId, datasetId), userId);
        Assert.True(full.HasImportedDatasets);
        Assert.Equal(4000m, full.Kpis.TotalRevenue); // 2000 + 1000 + 1000
        Assert.Equal(1600m, full.Kpis.TotalProfit);  // 800 + 400 + 400
        Assert.Equal(3, full.Kpis.TotalOrders);
        Assert.Equal(40.0m, full.Kpis.ProfitMarginPercent);
        Assert.Equal(2, full.MonthlyTrends.Count);
        Assert.Equal(0.0m, full.Kpis.RevenueGrowthPercent); // Feb (2000) vs Jan (2000)
        Assert.Equal("Laptop", full.TopProducts[0].Product);
        Assert.Equal("NA", full.Regions[0].Region);

        // Date filtered (Feb only)
        var febOnly = await sut.GetOverviewAsync(
            new AnalyticsQuery(workspaceId, datasetId, new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)),
            userId);
        Assert.Equal(2, febOnly.FilteredRowCount);
        Assert.Equal(2000m, febOnly.Kpis.TotalRevenue);
    }

    [Fact]
    public async Task ComparePeriodsAsync_ComputesDeltasBetweenTwoWindows()
    {
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var datasetId = Guid.NewGuid();

        var dataset = new Dataset
        {
            Id = datasetId,
            WorkspaceId = workspaceId,
            Name = "Sales",
            Status = DatasetStatus.Imported,
            RowCount = 2,
            Columns =
            [
                new DatasetColumn { ColumnIndex = 0, Name = "OrderDate", NormalizedName = "orderdate", DetectedType = ColumnDataType.Date, SemanticRole = ColumnSemanticRole.OrderDate },
                new DatasetColumn { ColumnIndex = 1, Name = "Revenue", NormalizedName = "revenue", DetectedType = ColumnDataType.Numeric, SemanticRole = ColumnSemanticRole.Revenue },
                new DatasetColumn { ColumnIndex = 2, Name = "Profit", NormalizedName = "profit", DetectedType = ColumnDataType.Numeric, SemanticRole = ColumnSemanticRole.Profit }
            ]
        };

        var rows = new List<DatasetRow>
        {
            MakeRow(datasetId, 1, new() { ["OrderDate"] = "2026-01-15", ["Revenue"] = "1000", ["Profit"] = "200" }),
            MakeRow(datasetId, 2, new() { ["OrderDate"] = "2026-02-15", ["Revenue"] = "1500", ["Profit"] = "450" })
        };

        var workspaceRepo = CreateWorkspaceRepoMock(workspaceId, userId);
        var datasetRepo = new Mock<IDatasetRepository>();
        datasetRepo.Setup(r => r.GetImportedByWorkspaceAsync(workspaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([dataset]);
        datasetRepo.Setup(r => r.GetAllRowsAsync(datasetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows);

        var sut = new AnalyticsService(datasetRepo.Object, workspaceRepo.Object);
        var comparison = await sut.ComparePeriodsAsync(
            new PeriodCompareRequest(
                workspaceId,
                datasetId,
                new DateOnly(2026, 1, 1),
                new DateOnly(2026, 1, 31),
                new DateOnly(2026, 2, 1),
                new DateOnly(2026, 2, 28)),
            userId);

        Assert.Equal(50.0m, comparison.RevenueDeltaPercent);
        Assert.Equal(125.0m, comparison.ProfitDeltaPercent);
        Assert.Equal(10.0m, comparison.MarginDeltaPoints); // 30% - 20%
    }

    private static Mock<IWorkspaceRepository> CreateWorkspaceRepoMock(Guid workspaceId, Guid userId)
    {
        var repo = new Mock<IWorkspaceRepository>();
        repo.Setup(r => r.GetByIdForUserAsync(workspaceId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Workspace
            {
                Id = workspaceId,
                Name = "Test",
                Slug = "test",
                OwnerId = userId,
                Members = [new WorkspaceMember { WorkspaceId = workspaceId, UserId = userId, Role = WorkspaceRole.Owner }]
            });
        return repo;
    }

    private static DatasetRow MakeRow(Guid datasetId, int index, Dictionary<string, string?> values) =>
        new()
        {
            DatasetId = datasetId,
            RowIndex = index,
            DataJson = JsonSerializer.Serialize(values)
        };
}
