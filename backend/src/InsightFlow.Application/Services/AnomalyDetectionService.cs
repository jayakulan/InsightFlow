using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed class AnomalyDetectionService(
    IAnalyticsService analyticsService,
    IDatasetRepository datasetRepository,
    IWorkspaceRepository workspaceRepository,
    IIntelligenceRepository intelligenceRepository,
    IMlServiceClient mlServiceClient,
    INotificationService notificationService,
    IRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : IAnomalyDetectionService
{
    public async Task<IReadOnlyList<AnomalyEventDto>> GetAnomaliesAsync(
        Guid workspaceId,
        Guid? datasetId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var items = await intelligenceRepository.GetAnomaliesAsync(workspaceId, datasetId, cancellationToken);
        return items.Select(a => MapDto(a, a.Dataset?.Name ?? "Dataset")).ToList();
    }

    public async Task<AnalyzeAnomaliesResultDto> AnalyzeAsync(
        AnalyzeAnomaliesRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(request.WorkspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(request.DatasetId, request.WorkspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{request.DatasetId}' was not found in this workspace.");

        if (dataset.Status != DatasetStatus.Imported)
        {
            throw new BadRequestException("Please confirm & import this dataset before running anomaly detection.");
        }

        var jobId = Guid.NewGuid();
        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("anomaly", jobId, request.WorkspaceId, "Processing", 20, "Aggregating time-series & regional metrics..."),
            cancellationToken);

        var overview = await analyticsService.GetOverviewAsync(
            new AnalyticsQuery(request.WorkspaceId, request.DatasetId, TopN: 20),
            userId,
            cancellationToken);

        var metric = NormalizeMetric(request.Metric);
        var seriesPoints = overview.MonthlyTrends.Select(m => new MlTimeSeriesPoint(
            m.MonthKey,
            metric switch
            {
                "Profit" => m.Profit,
                "Orders" => m.Orders,
                _ => m.Revenue
            },
            m.Orders)).ToList();

        var detectedEvents = new List<AnomalyEvent>();
        var engineUsed = "Statistical (.NET Z-Score, IQR, Rolling Avg, % Change)";

        if (request.Method is "auto" or "ml" && seriesPoints.Count >= 6)
        {
            await realtimeNotifier.SendJobProgressAsync(
                new JobProgressDto("anomaly", jobId, request.WorkspaceId, "Processing", 50, "Running ML outlier detection (Isolation Forest & LOF)..."),
                cancellationToken);

            var mlResult = await mlServiceClient.DetectAnomaliesAsync(metric, "ensemble", seriesPoints, cancellationToken);
            if (mlResult is not null)
            {
                engineUsed = $"Python FastAPI ML ({mlResult.Engine}) + .NET Statistical";
                foreach (var a in mlResult.Anomalies)
                {
                    detectedEvents.Add(new AnomalyEvent
                    {
                        WorkspaceId = request.WorkspaceId,
                        DatasetId = dataset.Id,
                        Metric = a.Metric,
                        AnomalyType = a.AnomalyType,
                        Severity = ParseSeverity(a.Severity),
                        Period = a.Period,
                        ActualValue = a.ActualValue,
                        ExpectedValue = a.ExpectedValue,
                        DeviationPercent = a.DeviationPercent,
                        Detector = a.Detector,
                        Explanation = a.Explanation,
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

        // Always run deterministic statistical checks (Z-score, IQR, Rolling Average, % Change, Regional outliers)
        var statisticalEvents = RunStatisticalDetection(request.WorkspaceId, dataset.Id, metric, overview);
        foreach (var stat in statisticalEvents)
        {
            var alreadyCaptured = detectedEvents.Any(e =>
                e.Period.Equals(stat.Period, StringComparison.OrdinalIgnoreCase) &&
                e.Metric.Equals(stat.Metric, StringComparison.OrdinalIgnoreCase));
            if (!alreadyCaptured)
            {
                detectedEvents.Add(stat);
            }
        }

        await intelligenceRepository.ReplaceDatasetAnomaliesAsync(dataset.Id, detectedEvents, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("anomaly", jobId, request.WorkspaceId, "Completed", 100, $"Detected {detectedEvents.Count} statistical/ML anomalies."),
            cancellationToken);

        await notificationService.CreateAndPushAsync(
            request.WorkspaceId,
            userId,
            "Anomaly Analysis Complete",
            $"Analyzed '{dataset.Name}' ({metric}) and found {detectedEvents.Count} anomaly event(s).",
            detectedEvents.Any(e => e.Severity == AnomalySeverity.High) ? "warning" : "info",
            dataset.Id,
            cancellationToken);

        var dtos = detectedEvents
            .OrderByDescending(e => e.Severity)
            .ThenBy(e => e.Period)
            .Select(e => MapDto(e, dataset.Name))
            .ToList();

        return new AnalyzeAnomaliesResultDto(
            dataset.Id,
            dataset.Name,
            engineUsed,
            seriesPoints.Count + overview.Regions.Count,
            dtos.Count,
            dtos);
    }

    public static List<AnomalyEvent> RunStatisticalDetection(
        Guid workspaceId,
        Guid datasetId,
        string metric,
        AnalyticsOverviewDto overview)
    {
        var results = new List<AnomalyEvent>();
        var trends = overview.MonthlyTrends;

        if (trends.Count >= 4)
        {
            var values = trends.Select(m => (double)(metric switch
            {
                "Profit" => m.Profit,
                "Orders" => m.Orders,
                _ => m.Revenue
            })).ToList();

            var mean = values.Average();
            var std = Math.Sqrt(values.Sum(v => Math.Pow(v - mean, 2)) / values.Count);
            if (std < 1e-6) std = 1e-6;

            var sorted = values.OrderBy(v => v).ToList();
            var q1 = sorted[sorted.Count / 4];
            var q3 = sorted[(3 * sorted.Count) / 4];
            var iqr = Math.Max(q3 - q1, 1e-6);
            var lowerFence = q1 - 1.5 * iqr;
            var upperFence = q3 + 1.5 * iqr;
            var median = sorted[sorted.Count / 2];

            for (var i = 0; i < trends.Count; i++)
            {
                var val = values[i];
                var zScore = (val - mean) / std;
                var isIqr = val < lowerFence || val > upperFence;

                double? rollingAvg = i >= 3 ? values.Skip(i - 3).Take(3).Average() : null;
                var rollingDevPct = rollingAvg.HasValue && rollingAvg.Value != 0
                    ? ((val - rollingAvg.Value) / Math.Abs(rollingAvg.Value)) * 100.0
                    : 0.0;
                var isRollingOutlier = rollingAvg.HasValue && Math.Abs(rollingDevPct) >= 40.0;

                double? pctChange = i >= 1 && values[i - 1] != 0
                    ? ((val - values[i - 1]) / Math.Abs(values[i - 1])) * 100.0
                    : null;
                var isMomJump = pctChange.HasValue && Math.Abs(pctChange.Value) >= 50.0;

                if (Math.Abs(zScore) >= 1.9 || isIqr || isRollingOutlier || isMomJump)
                {
                    var detectors = new List<string>();
                    if (Math.Abs(zScore) >= 1.9) detectors.Add($"Z-Score ({zScore:F2})");
                    if (isIqr) detectors.Add("IQR Fence");
                    if (isRollingOutlier) detectors.Add("3-Mo Rolling Avg");
                    if (isMomJump) detectors.Add("MoM % Change");

                    var baseline = rollingAvg ?? (median != 0 ? median : mean);
                    var devPct = baseline != 0 ? ((val - baseline) / Math.Abs(baseline)) * 100.0 : 0.0;
                    var direction = val >= baseline ? "Spike" : "Drop";
                    var severity = Math.Abs(zScore) >= 2.5 || Math.Abs(devPct) >= 60.0
                        ? AnomalySeverity.High
                        : Math.Abs(zScore) >= 1.9 || Math.Abs(devPct) >= 35.0
                            ? AnomalySeverity.Medium
                            : AnomalySeverity.Low;

                    results.Add(new AnomalyEvent
                    {
                        WorkspaceId = workspaceId,
                        DatasetId = datasetId,
                        Metric = metric,
                        AnomalyType = $"{metric} {direction}",
                        Severity = severity,
                        Period = trends[i].Label,
                        ActualValue = Math.Round((decimal)val, 2),
                        ExpectedValue = Math.Round((decimal)baseline, 2),
                        DeviationPercent = Math.Round((decimal)devPct, 1),
                        Detector = string.Join(" + ", detectors),
                        Explanation =
                            $"{metric} in {trends[i].Label} was {val:N2} vs. expected baseline {baseline:N2} ({devPct:+0.0;-0.0}%), flagged by {string.Join(", ", detectors)}. Statistical outliers may reflect seasonal campaigns or supply shifts.",
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
            }
        }

        // Regional outlier check via IQR / Z-score across regions
        if (overview.Regions.Count >= 4)
        {
            var regValues = overview.Regions.Select(r => (double)r.Revenue).ToList();
            var regMean = regValues.Average();
            var regStd = Math.Sqrt(regValues.Sum(v => Math.Pow(v - regMean, 2)) / regValues.Count);
            if (regStd > 1e-6)
            {
                for (var i = 0; i < overview.Regions.Count; i++)
                {
                    var z = (regValues[i] - regMean) / regStd;
                    if (Math.Abs(z) >= 1.75)
                    {
                        var region = overview.Regions[i];
                        var devPct = regMean != 0 ? ((regValues[i] - regMean) / regMean) * 100.0 : 0.0;
                        results.Add(new AnomalyEvent
                        {
                            WorkspaceId = workspaceId,
                            DatasetId = datasetId,
                            Metric = "Regional Revenue",
                            AnomalyType = regValues[i] >= regMean ? "Regional Concentration Spike" : "Regional Underperformance",
                            Severity = Math.Abs(z) >= 2.2 ? AnomalySeverity.High : AnomalySeverity.Low,
                            Period = region.Region,
                            ActualValue = region.Revenue,
                            ExpectedValue = Math.Round((decimal)regMean, 2),
                            DeviationPercent = Math.Round((decimal)devPct, 1),
                            Detector = $"Regional Z-Score ({z:F2})",
                            Explanation =
                                $"Region '{region.Region}' recorded {region.Revenue:N2} revenue compared to the regional average of {regMean:N2} ({devPct:+0.0;-0.0}%).",
                            CreatedAtUtc = DateTime.UtcNow
                        });
                    }
                }
            }
        }

        return results;
    }

    private static string NormalizeMetric(string metric) =>
        metric.Trim().ToLowerInvariant() switch
        {
            "profit" => "Profit",
            "orders" => "Orders",
            _ => "Revenue"
        };

    private static AnomalySeverity ParseSeverity(string severity) =>
        severity.Trim().ToLowerInvariant() switch
        {
            "high" => AnomalySeverity.High,
            "low" => AnomalySeverity.Low,
            _ => AnomalySeverity.Medium
        };

    private static AnomalyEventDto MapDto(AnomalyEvent a, string datasetName) =>
        new(
            a.Id,
            a.DatasetId,
            datasetName,
            a.Metric,
            a.AnomalyType,
            a.Severity,
            a.Period,
            a.ActualValue,
            a.ExpectedValue,
            a.DeviationPercent,
            a.Detector,
            a.Explanation,
            a.CreatedAtUtc);
}
