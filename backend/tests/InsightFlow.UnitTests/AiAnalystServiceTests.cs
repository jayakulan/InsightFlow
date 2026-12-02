using System.Text.Json;
using InsightFlow.Application.DTOs.AI;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.Interfaces;
using InsightFlow.Application.Services;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;
using Moq;
using Xunit;

namespace InsightFlow.UnitTests;

public class AiAnalystServiceTests
{
    [Fact]
    public async Task AskAsync_ExecutesToolCall_AndBuildsVerifiedChartFromBackendData()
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

        var datasetRepo = new Mock<IDatasetRepository>();
        datasetRepo.Setup(r => r.GetByIdWithDetailsAsync(datasetId, workspaceId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dataset
            {
                Id = datasetId,
                WorkspaceId = workspaceId,
                Name = "Retail Sales",
                Status = DatasetStatus.Imported,
                RowCount = 24,
                ColumnCount = 11,
                QualityScore = 98.5,
                Columns =
                [
                    new DatasetColumn { ColumnIndex = 0, Name = "Region", DetectedType = ColumnDataType.Categorical, SemanticRole = ColumnSemanticRole.Region },
                    new DatasetColumn { ColumnIndex = 1, Name = "Revenue", DetectedType = ColumnDataType.Numeric, SemanticRole = ColumnSemanticRole.Revenue }
                ]
            });

        var analyticsService = new Mock<IAnalyticsService>();
        analyticsService.Setup(a => a.GetRegionPerformanceAsync(It.IsAny<AnalyticsQuery>(), userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(
            [
                new RegionPerformanceDto("North America", 55000m, 22000m, 10, 40.0m),
                new RegionPerformanceDto("Europe", 30000m, 12000m, 7, 40.0m)
            ]);

        var openAiMock = new Mock<IOpenAiChatClient>();
        openAiMock.SetupSequence(c => c.CompleteAsync(
                It.IsAny<IReadOnlyList<OpenAiMessage>>(),
                It.IsAny<IReadOnlyList<OpenAiToolDefinition>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            // Round 1: model requests GetSalesByRegion tool
            .ReturnsAsync(new OpenAiCompletionResult(
                null,
                [new OpenAiToolCall("call_1", "GetSalesByRegion", "{}")],
                "tool_calls"))
            // Round 2: model returns structured JSON referencing regions chart
            .ReturnsAsync(new OpenAiCompletionResult(
                JsonSerializer.Serialize(new
                {
                    answer = "North America led regional sales with $55,000 in revenue, followed by Europe with $30,000.",
                    keyFindings = new[] { "North America generated $55,000 revenue (40.0% margin)" },
                    followUpQuestions = new[] { "Which products drove North America revenue?" },
                    missingDataNote = (string?)null,
                    chartRequest = new
                    {
                        chartType = "bar",
                        source = "regions",
                        metric = "revenue_and_profit",
                        title = "Regional Revenue & Profit",
                        subtitle = "Verified from Retail Sales"
                    }
                }),
                [],
                "stop"));

        var chatRepo = new Mock<IChatRepository>();
        var sut = new AiAnalystService(
            analyticsService.Object,
            datasetRepo.Object,
            workspaceRepo.Object,
            chatRepo.Object,
            openAiMock.Object,
            Mock.Of<IUnitOfWork>());

        var response = await sut.AskAsync(
            new AiChatRequest(workspaceId, datasetId, null, "Show sales by region"),
            userId);

        Assert.Contains("$55,000", response.AssistantMessage.Content);
        Assert.NotNull(response.AssistantMessage.Structured);
        Assert.Single(response.AssistantMessage.Structured!.Evidence);
        Assert.Equal("GetSalesByRegion", response.AssistantMessage.Structured.Evidence[0].ToolName);

        var chart = response.AssistantMessage.Structured.Chart;
        Assert.NotNull(chart);
        Assert.Equal("bar", chart!.ChartType);
        Assert.Equal(["North America", "Europe"], chart.Categories);
        Assert.Equal(55000m, chart.Series[0].Data[0]);
        Assert.Equal(22000m, chart.Series[1].Data[0]);

        chatRepo.Verify(r => r.AddSessionAsync(It.IsAny<ChatSession>(), It.IsAny<CancellationToken>()), Times.Once);
        chatRepo.Verify(r => r.AddMessageAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
