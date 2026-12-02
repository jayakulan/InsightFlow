using System.Text;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Dataset;
using InsightFlow.Application.Interfaces;
using InsightFlow.Application.Services;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;
using InsightFlow.Infrastructure.Analytics;
using Moq;
using Xunit;

namespace InsightFlow.UnitTests;

public class DatasetModuleTests
{
    [Fact]
    public async Task DatasetParser_InfersTypesRolesMissingValuesAndDuplicates()
    {
        var csv = """
            OrderId,OrderDate,Product,Category,Region,Customer,Quantity,UnitPrice,Revenue,Cost,Profit
            ORD-1001,2026-01-12,ProBook Ultra 15,Electronics,North America,Acme Corp,2,1200,2400,1500,900
            ORD-1002,2026-01-15,ErgoChair Studio,Home & Office,Europe,Globex Inc,3,450,1350,,480
            ORD-1001,2026-01-12,ProBook Ultra 15,Electronics,North America,Acme Corp,2,1200,2400,1500,900
            """;

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var parser = new DatasetParser();

        var result = await parser.ParseAsync(stream, ".csv");

        Assert.Equal(11, result.Columns.Count);
        Assert.Equal(3, result.Rows.Count);
        Assert.Equal(1, result.DuplicateRowCount);
        Assert.Equal(1, result.MissingValueCount);
        Assert.True(result.QualityScore > 80 && result.QualityScore < 100);

        var orderDateCol = result.Columns.First(c => c.Name == "OrderDate");
        Assert.Equal(ColumnDataType.Date, orderDateCol.DetectedType);
        Assert.Equal(ColumnSemanticRole.OrderDate, orderDateCol.SemanticRole);

        var revenueCol = result.Columns.First(c => c.Name == "Revenue");
        Assert.Equal(ColumnDataType.Numeric, revenueCol.DetectedType);
        Assert.Equal(ColumnSemanticRole.Revenue, revenueCol.SemanticRole);

        var costCol = result.Columns.First(c => c.Name == "Cost");
        Assert.Equal(1, costCol.NullCount);
    }

    [Fact]
    public async Task DatasetService_UploadAsync_RejectsViewerRole()
    {
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var workspaceRepo = new Mock<IWorkspaceRepository>();
        workspaceRepo.Setup(r => r.GetByIdForUserAsync(workspaceId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Workspace
            {
                Id = workspaceId,
                Name = "Test",
                Slug = "test",
                OwnerId = Guid.NewGuid(),
                Members = [new WorkspaceMember { WorkspaceId = workspaceId, UserId = userId, Role = WorkspaceRole.Viewer }]
            });

        var sut = new DatasetService(
            Mock.Of<IDatasetRepository>(),
            workspaceRepo.Object,
            Mock.Of<IFileStorageService>(),
            new DatasetParser(),
            Mock.Of<IUnitOfWork>());

        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes("a,b\n1,2\n"));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            sut.UploadAsync(new UploadDatasetInput(workspaceId, userId, "Test", "data.csv", stream.Length, stream)));
    }

    [Fact]
    public async Task DatasetService_ConfirmImportAsync_RemovesDuplicatesWhenRequested()
    {
        var workspaceId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var datasetId = Guid.NewGuid();

        var workspaceRepo = new Mock<IWorkspaceRepository>();
        workspaceRepo.Setup(r => r.GetByIdForUserAsync(workspaceId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Workspace
            {
                Id = workspaceId,
                Name = "Test",
                Slug = "test",
                OwnerId = userId,
                Members = [new WorkspaceMember { WorkspaceId = workspaceId, UserId = userId, Role = WorkspaceRole.Owner }]
            });

        var dataset = new Dataset
        {
            Id = datasetId,
            WorkspaceId = workspaceId,
            Name = "Sales",
            RowCount = 10,
            ColumnCount = 4,
            DuplicateRowCount = 2,
            MissingValueCount = 0,
            Status = DatasetStatus.Validated
        };

        var datasetRepo = new Mock<IDatasetRepository>();
        datasetRepo.Setup(r => r.GetByIdWithDetailsAsync(datasetId, workspaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dataset);
        datasetRepo.Setup(r => r.DeleteDuplicateRowsAsync(datasetId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(2);

        var sut = new DatasetService(
            datasetRepo.Object,
            workspaceRepo.Object,
            Mock.Of<IFileStorageService>(),
            new DatasetParser(),
            Mock.Of<IUnitOfWork>());

        var result = await sut.ConfirmImportAsync(
            datasetId,
            workspaceId,
            userId,
            new ConfirmDatasetImportRequest(RemoveDuplicates: true));

        Assert.Equal(DatasetStatus.Imported, result.Status);
        Assert.Equal(8, result.RowCount);
        Assert.Equal(0, result.DuplicateRowCount);
        Assert.Equal(100.0, result.QualityScore);
        datasetRepo.Verify(r => r.AddImportJobAsync(It.IsAny<DatasetImportJob>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
