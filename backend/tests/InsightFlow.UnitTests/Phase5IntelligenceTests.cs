using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using InsightFlow.Application.Services;
using InsightFlow.Domain.Enums;
using InsightFlow.Infrastructure.Reporting;
using Xunit;

namespace InsightFlow.UnitTests;

public class Phase5IntelligenceTests
{
    [Fact]
    public void StatisticalAnomalyDetection_FlagsClearSpikeWithExplanation()
    {
        var trends = Enumerable.Range(1, 11)
            .Select(m => new MonthlyTrendPointDto($"2025-{m:00}", $"M{m}", 5000m + m * 100m, 2000m, 3000m, 10, 40m))
            .ToList();
        trends.Add(new MonthlyTrendPointDto("2025-12", "Dec 2025", 25000m, 10000m, 15000m, 40, 40m));

        var overview = new AnalyticsOverviewDto(
            true, [], Guid.NewGuid(), "Retail", 12, 12, null, null,
            new DatasetCapabilitiesDto(true, true, true, true, false, false, false, null, null),
            new KpiMetricsDto(86600m, 32000m, 48000m, 150, 150, 577m, 37m, 300m, 400m, 300m),
            trends, [], [], []);

        var events = AnomalyDetectionService.RunStatisticalDetection(Guid.NewGuid(), Guid.NewGuid(), "Revenue", overview);

        Assert.NotEmpty(events);
        var dec = events.FirstOrDefault(e => e.Period == "Dec 2025");
        Assert.NotNull(dec);
        Assert.Equal(AnomalySeverity.High, dec!.Severity);
        Assert.DoesNotContain("fraud", dec.Explanation, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BaselineForecasting_UsesChronologicalSplitAndProducesConfidenceBounds()
    {
        var historical = Enumerable.Range(1, 12)
            .Select(m => new ForecastHistoricalPointDto($"2025-{m:00}", $"2025-{m:00}", 4000m + m * 500m))
            .ToList();

        var result = ForecastingService.RunBaselineForecast(historical, 3);

        Assert.Equal(3, result.Predictions.Count);
        Assert.Equal(9, result.Evaluation.TrainSize);
        Assert.Equal(3, result.Evaluation.TestSize);
        Assert.True(result.Evaluation.Rmse >= 0);

        foreach (var pred in result.Predictions)
        {
            Assert.True(pred.LowerBound <= pred.PredictedValue);
            Assert.True(pred.PredictedValue <= pred.UpperBound);
        }
    }

    [Fact]
    public void ReportDocumentGenerator_ProducesValidPdfAndExcelSignatures()
    {
        var overview = new AnalyticsOverviewDto(
            true, [], Guid.NewGuid(), "Retail Sales", 24, 24, null, null,
            new DatasetCapabilitiesDto(true, true, true, true, true, true, true, null, null),
            new KpiMetricsDto(106435m, 48795m, 57640m, 24, 200, 4434.79m, 45.8m, 10m, 12m, 5m),
            [new MonthlyTrendPointDto("2025-12", "Dec 2025", 10000m, 4000m, 6000m, 3, 40m)],
            [new CategoryPerformanceDto("Electronics", 60000m, 25000m, 12, 56.4m)],
            [new RegionPerformanceDto("North America", 59715m, 27000m, 11, 45.2m)],
            [new ProductPerformanceDto("ProBook Ultra 15", "Electronics", 51250m, 18450m, 41, 6, 36.0m)]);

        var generator = new ReportDocumentGenerator();
        var input = new ReportDocumentInput(
            "Q4 Executive Report",
            "Retail Sales",
            DateTime.UtcNow,
            "Revenue reached $106,435 with 45.8% margin.",
            ["Focus on Electronics category."],
            overview,
            [],
            null);

        var pdf = generator.GeneratePdf(input);
        var excel = generator.GenerateExcel(input);

        // PDF starts with %PDF
        Assert.True(pdf.Length > 500);
        Assert.Equal((byte)'%', pdf[0]);
        Assert.Equal((byte)'P', pdf[1]);
        Assert.Equal((byte)'D', pdf[2]);
        Assert.Equal((byte)'F', pdf[3]);

        // XLSX starts with PK\x03\x04
        Assert.True(excel.Length > 1000);
        Assert.Equal(0x50, excel[0]);
        Assert.Equal(0x4B, excel[1]);
    }
}
