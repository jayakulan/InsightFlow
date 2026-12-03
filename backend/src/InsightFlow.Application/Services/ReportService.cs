using System.Text.Json;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace InsightFlow.Application.Services;

public sealed class ReportService(
    IIntelligenceRepository intelligenceRepository,
    IDatasetRepository datasetRepository,
    IWorkspaceRepository workspaceRepository,
    IAnalyticsService analyticsService,
    IAnomalyDetectionService anomalyDetectionService,
    IForecastingService forecastingService,
    IOpenAiChatClient openAiChatClient,
    IReportDocumentGenerator documentGenerator,
    IFileStorageService fileStorageService,
    IBackgroundJobQueue backgroundJobQueue,
    INotificationService notificationService,
    IRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : IReportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<ReportJobDto>> GetReportsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var jobs = await intelligenceRepository.GetReportJobsAsync(workspaceId, cancellationToken);
        return jobs.Select(MapDto).ToList();
    }

    public async Task<ReportJobDto> GetByIdAsync(
        Guid id,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var job = await intelligenceRepository.GetReportJobByIdAsync(id, workspaceId, cancellationToken)
            ?? throw new NotFoundException("Report job not found.");

        return MapDto(job);
    }

    public async Task<ReportJobDto> EnqueueReportAsync(
        GenerateReportRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(request.WorkspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(request.DatasetId, request.WorkspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{request.DatasetId}' was not found in this workspace.");

        if (dataset.Status != DatasetStatus.Imported)
        {
            throw new BadRequestException("Please confirm & import this dataset before generating a report.");
        }

        var title = string.IsNullOrWhiteSpace(request.Title)
            ? $"{dataset.Name} — Executive Intelligence Report"
            : request.Title.Trim();

        var job = new ReportJob
        {
            WorkspaceId = request.WorkspaceId,
            DatasetId = dataset.Id,
            RequestedByUserId = userId,
            Title = title,
            Status = ReportJobStatus.Pending,
            ProgressPercent = 5,
            ProgressMessage = "Queued for background report generation...",
            CreatedAtUtc = DateTime.UtcNow
        };

        await intelligenceRepository.AddReportJobAsync(job, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("report", job.Id, job.WorkspaceId, "Pending", 5, "Report job queued..."),
            cancellationToken);

        var jobId = job.Id;
        await backgroundJobQueue.EnqueueAsync(async (sp, ct) =>
        {
            var scopedReportService = sp.GetRequiredService<IReportService>();
            await scopedReportService.ProcessReportJobAsync(jobId, ct);
        }, cancellationToken);

        job.Dataset = dataset;
        return MapDto(job);
    }

    public async Task ProcessReportJobAsync(Guid reportJobId, CancellationToken cancellationToken = default)
    {
        var job = await intelligenceRepository.GetReportJobInternalAsync(reportJobId, cancellationToken);
        if (job is null) return;

        try
        {
            await UpdateProgressAsync(job, ReportJobStatus.Processing, 20, "Calculating business KPIs, trends & segments...", cancellationToken);

            var overview = await analyticsService.GetOverviewAsync(
                new AnalyticsQuery(job.WorkspaceId, job.DatasetId, TopN: 10),
                job.RequestedByUserId,
                cancellationToken);

            var anomalies = await anomalyDetectionService.GetAnomaliesAsync(
                job.WorkspaceId,
                job.DatasetId,
                job.RequestedByUserId,
                cancellationToken);

            if (anomalies.Count == 0 && overview.MonthlyTrends.Count >= 4)
            {
                var analyzed = await anomalyDetectionService.AnalyzeAsync(
                    new AnalyzeAnomaliesRequest(job.WorkspaceId, job.DatasetId, "Revenue", "statistical"),
                    job.RequestedByUserId,
                    cancellationToken);
                anomalies = analyzed.Anomalies;
            }

            var forecasts = await forecastingService.GetForecastRunsAsync(
                job.WorkspaceId,
                job.DatasetId,
                job.RequestedByUserId,
                cancellationToken);
            var latestForecast = forecasts.FirstOrDefault();

            await UpdateProgressAsync(job, ReportJobStatus.Processing, 50, "Generating AI executive summary & recommendations...", cancellationToken);

            var (summary, recommendations) = await GenerateExecutiveNarrativeAsync(
                job.Title,
                overview,
                anomalies,
                latestForecast,
                cancellationToken);

            await UpdateProgressAsync(job, ReportJobStatus.Processing, 80, "Rendering PDF and Excel report documents...", cancellationToken);

            var docInput = new ReportDocumentInput(
                job.Title,
                job.Dataset?.Name ?? overview.DatasetName ?? "Dataset",
                DateTime.UtcNow,
                summary,
                recommendations,
                overview,
                anomalies,
                latestForecast);

            var pdfBytes = documentGenerator.GeneratePdf(docInput);
            var excelBytes = documentGenerator.GenerateExcel(docInput);

            var pdfKey = await fileStorageService.SaveBytesAsync(
                job.WorkspaceId,
                "reports",
                $"{job.Id:N}.pdf",
                pdfBytes,
                cancellationToken);

            var excelKey = await fileStorageService.SaveBytesAsync(
                job.WorkspaceId,
                "reports",
                $"{job.Id:N}.xlsx",
                excelBytes,
                cancellationToken);

            job.Status = ReportJobStatus.Completed;
            job.ProgressPercent = 100;
            job.ProgressMessage = "Report ready for PDF & Excel export.";
            job.ExecutiveSummary = summary;
            job.RecommendationsJson = JsonSerializer.Serialize(recommendations, JsonOptions);
            job.PdfStorageKey = pdfKey;
            job.ExcelStorageKey = excelKey;
            job.CompletedAtUtc = DateTime.UtcNow;
            job.UpdatedAtUtc = DateTime.UtcNow;

            intelligenceRepository.UpdateReportJob(job);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.SendJobProgressAsync(
                new JobProgressDto("report", job.Id, job.WorkspaceId, "Completed", 100, "Report ready for download."),
                cancellationToken);

            await notificationService.CreateAndPushAsync(
                job.WorkspaceId,
                job.RequestedByUserId,
                "Executive Report Ready",
                $"'{job.Title}' finished generating (PDF & Excel ready).",
                "success",
                job.Id,
                cancellationToken);
        }
        catch (Exception ex)
        {
            job.Status = ReportJobStatus.Failed;
            job.ProgressPercent = 100;
            job.ProgressMessage = "Report generation failed.";
            job.ErrorMessage = ex.Message.Length > 480 ? ex.Message[..480] : ex.Message;
            job.UpdatedAtUtc = DateTime.UtcNow;

            intelligenceRepository.UpdateReportJob(job);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            await realtimeNotifier.SendJobProgressAsync(
                new JobProgressDto("report", job.Id, job.WorkspaceId, "Failed", 100, job.ErrorMessage),
                cancellationToken);

            await notificationService.CreateAndPushAsync(
                job.WorkspaceId,
                job.RequestedByUserId,
                "Report Generation Failed",
                $"'{job.Title}' encountered an error: {job.ErrorMessage}",
                "error",
                job.Id,
                cancellationToken);
        }
    }

    public async Task<(byte[] Content, string ContentType, string FileName)> DownloadAsync(
        Guid id,
        Guid workspaceId,
        Guid userId,
        string format,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var job = await intelligenceRepository.GetReportJobByIdAsync(id, workspaceId, cancellationToken)
            ?? throw new NotFoundException("Report job not found.");

        if (job.Status != ReportJobStatus.Completed)
        {
            throw new BadRequestException("Report is not completed yet.");
        }

        var normalized = format.Trim().ToLowerInvariant();
        if (normalized == "pdf" && !string.IsNullOrWhiteSpace(job.PdfStorageKey))
        {
            var bytes = await fileStorageService.ReadBytesAsync(job.PdfStorageKey, cancellationToken);
            return (bytes, "application/pdf", $"{SanitizeSlug(job.Title)}.pdf");
        }

        if (normalized is "xlsx" or "excel" && !string.IsNullOrWhiteSpace(job.ExcelStorageKey))
        {
            var bytes = await fileStorageService.ReadBytesAsync(job.ExcelStorageKey, cancellationToken);
            return (bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{SanitizeSlug(job.Title)}.xlsx");
        }

        throw new BadRequestException("Unsupported export format. Use 'pdf' or 'xlsx'.");
    }

    private async Task UpdateProgressAsync(
        ReportJob job,
        ReportJobStatus status,
        int percent,
        string message,
        CancellationToken cancellationToken)
    {
        job.Status = status;
        job.ProgressPercent = percent;
        job.ProgressMessage = message;
        job.UpdatedAtUtc = DateTime.UtcNow;

        intelligenceRepository.UpdateReportJob(job);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("report", job.Id, job.WorkspaceId, status.ToString(), percent, message),
            cancellationToken);
    }

    private async Task<(string Summary, IReadOnlyList<string> Recommendations)> GenerateExecutiveNarrativeAsync(
        string title,
        AnalyticsOverviewDto overview,
        IReadOnlyList<AnomalyEventDto> anomalies,
        ForecastRunDto? forecast,
        CancellationToken cancellationToken)
    {
        try
        {
            var factsPayload = JsonSerializer.Serialize(new
            {
                title,
                dataset = overview.DatasetName,
                overview.Kpis,
                topRegions = overview.Regions.Take(5),
                topCategories = overview.Categories.Take(5),
                topProducts = overview.TopProducts.Take(5),
                anomalyCount = anomalies.Count,
                topAnomalies = anomalies.Take(5).Select(a => new { a.Period, a.AnomalyType, a.Severity, a.ActualValue, a.ExpectedValue, a.DeviationPercent }),
                forecast = forecast is null ? null : new { forecast.ModelUsed, forecast.Evaluation, nextPeriods = forecast.Predictions.Take(3) }
            }, JsonOptions);

            var messages = new List<OpenAiMessage>
            {
                new("system", """
                    You are an executive BI report writer. Write a concise executive summary and 3-5 actionable recommendations strictly grounded in the provided JSON analytics, anomaly, and forecast facts. Never invent metrics.
                    Respond ONLY with valid JSON:
                    {
                      "executiveSummary": "2-3 sentence executive paragraph citing actual KPIs, top segments, anomalies, and forecast outlook.",
                      "recommendations": ["Actionable recommendation 1", "Actionable recommendation 2", "Actionable recommendation 3"]
                    }
                    """),
                new("user", $"Generate an executive summary and recommendations from these verified analytics facts:\n{factsPayload}")
            };

            var completion = await openAiChatClient.CompleteAsync(messages, [], requireJsonResponse: true, cancellationToken);
            if (!string.IsNullOrWhiteSpace(completion.Content))
            {
                var parsed = JsonSerializer.Deserialize<AiReportNarrative>(completion.Content, JsonOptions);
                if (!string.IsNullOrWhiteSpace(parsed?.ExecutiveSummary))
                {
                    return (parsed.ExecutiveSummary, parsed.Recommendations ?? []);
                }
            }
        }
        catch
        {
            // Fall back cleanly to deterministic data-grounded narrative if OpenAI quota/network is unavailable
        }

        return BuildDeterministicNarrative(overview, anomalies, forecast);
    }

    private static (string Summary, IReadOnlyList<string> Recommendations) BuildDeterministicNarrative(
        AnalyticsOverviewDto overview,
        IReadOnlyList<AnomalyEventDto> anomalies,
        ForecastRunDto? forecast)
    {
        var k = overview.Kpis;
        var topRegion = overview.Regions.FirstOrDefault();
        var topProduct = overview.TopProducts.FirstOrDefault();

        var summary =
            $"Across {overview.TotalDatasetRowCount} records in '{overview.DatasetName}', total revenue reached ${k.TotalRevenue:N2} " +
            $"with ${k.TotalProfit:N2} total profit ({k.ProfitMarginPercent:F1}% profit margin) across {k.TotalOrders:N0} orders (AOV: ${k.AverageOrderValue:N2}). " +
            (topRegion is not null ? $"{topRegion.Region} led regional performance at ${topRegion.Revenue:N2}. " : "") +
            (anomalies.Count > 0 ? $"Statistical analysis surfaced {anomalies.Count} notable anomaly event(s) requiring review." : "No severe statistical anomalies were detected.");

        var recs = new List<string>();
        if (topProduct is not null)
        {
            recs.Add($"Expand inventory and marketing focus on top-performing product '{topProduct.Product}' (${topProduct.Revenue:N2} revenue, {topProduct.ProfitMarginPercent:F1}% margin).");
        }
        if (topRegion is not null)
        {
            recs.Add($"Benchmark playbooks from '{topRegion.Region}' (${topRegion.Revenue:N2}) to lift under-indexed regional territories.");
        }
        if (anomalies.Any(a => a.Severity == AnomalySeverity.High))
        {
            var high = anomalies.First(a => a.Severity == AnomalySeverity.High);
            recs.Add($"Investigate the high-severity {high.AnomalyType} in {high.Period} ({high.DeviationPercent:+0.0;-0.0}% vs baseline).");
        }
        if (forecast is not null && forecast.Predictions.Count > 0)
        {
            var next = forecast.Predictions[0];
            recs.Add($"Plan capacity around projected {forecast.Metric} of ${next.PredictedValue:N2} in {next.Label} (model: {forecast.ModelUsed}, RMSE: {forecast.Evaluation.Rmse:N2}).");
        }
        if (recs.Count == 0)
        {
            recs.Add("Continue tracking monthly revenue growth and profit margin trends as new operational records are imported.");
        }

        return (summary, recs);
    }

    private static string SanitizeSlug(string title)
    {
        var chars = title.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray();
        var slug = new string(chars).Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "insightflow-report" : slug[..Math.Min(60, slug.Length)];
    }

    private static ReportJobDto MapDto(ReportJob j)
    {
        var recs = string.IsNullOrWhiteSpace(j.RecommendationsJson)
            ? []
            : JsonSerializer.Deserialize<List<string>>(j.RecommendationsJson, JsonOptions) ?? [];

        return new ReportJobDto(
            j.Id,
            j.WorkspaceId,
            j.DatasetId,
            j.Dataset?.Name ?? "Dataset",
            j.Title,
            j.Status,
            j.ProgressPercent,
            j.ProgressMessage,
            j.ExecutiveSummary,
            recs,
            !string.IsNullOrWhiteSpace(j.PdfStorageKey),
            !string.IsNullOrWhiteSpace(j.ExcelStorageKey),
            j.ErrorMessage,
            j.CreatedAtUtc,
            j.CompletedAtUtc);
    }

    private sealed record AiReportNarrative(string? ExecutiveSummary, IReadOnlyList<string>? Recommendations);
}
