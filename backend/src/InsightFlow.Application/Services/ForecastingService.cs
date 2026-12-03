using System.Globalization;
using System.Text.Json;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed class ForecastingService(
    IAnalyticsService analyticsService,
    IDatasetRepository datasetRepository,
    IWorkspaceRepository workspaceRepository,
    IIntelligenceRepository intelligenceRepository,
    IMlServiceClient mlServiceClient,
    INotificationService notificationService,
    IRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : IForecastingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<IReadOnlyList<ForecastRunDto>> GetForecastRunsAsync(
        Guid workspaceId,
        Guid? datasetId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var runs = await intelligenceRepository.GetForecastRunsAsync(workspaceId, datasetId, cancellationToken);
        return runs.Select(r => MapDto(r, r.Dataset?.Name ?? "Dataset")).ToList();
    }

    public async Task<ForecastRunDto> GetByIdAsync(
        Guid id,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var run = await intelligenceRepository.GetForecastRunByIdAsync(id, workspaceId, cancellationToken)
            ?? throw new NotFoundException("Forecast run not found.");

        return MapDto(run, run.Dataset?.Name ?? "Dataset");
    }

    public async Task<ForecastRunDto> GenerateForecastAsync(
        GenerateForecastRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(request.WorkspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(request.DatasetId, request.WorkspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{request.DatasetId}' was not found in this workspace.");

        if (dataset.Status != DatasetStatus.Imported)
        {
            throw new BadRequestException("Please confirm & import this dataset before running sales forecasting.");
        }

        var jobId = Guid.NewGuid();
        var horizon = Math.Clamp(request.HorizonMonths, 1, 24);
        var metric = NormalizeMetric(request.Metric);

        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("forecast", jobId, request.WorkspaceId, "Processing", 25, "Preparing chronological monthly series..."),
            cancellationToken);

        var trends = await analyticsService.GetMonthlyTrendsAsync(
            new AnalyticsQuery(request.WorkspaceId, request.DatasetId),
            userId,
            cancellationToken);

        if (trends.Count < 3)
        {
            throw new BadRequestException("At least 3 chronological months of data are required to generate and evaluate a forecast.");
        }

        var historical = trends.Select(t => new ForecastHistoricalPointDto(
            t.MonthKey,
            t.Label,
            metric switch
            {
                "Profit" => t.Profit,
                "Orders" => t.Orders,
                _ => t.Revenue
            })).ToList();

        var mlPoints = historical.Select(h => new MlTimeSeriesPoint(h.Period, h.ActualValue)).ToList();

        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("forecast", jobId, request.WorkspaceId, "Processing", 55, "Running chronological train/test evaluation & projection..."),
            cancellationToken);

        var mlResponse = await mlServiceClient.PredictForecastAsync(
            metric,
            horizon,
            request.ModelType,
            mlPoints,
            cancellationToken);

        var resolved = mlResponse ?? RunBaselineForecast(historical, horizon);

        var entity = new ForecastRun
        {
            WorkspaceId = request.WorkspaceId,
            DatasetId = dataset.Id,
            Metric = metric,
            HorizonMonths = horizon,
            ModelUsed = resolved.ModelUsed,
            Engine = resolved.Engine,
            TrainSize = resolved.Evaluation.TrainSize,
            TestSize = resolved.Evaluation.TestSize,
            Mae = resolved.Evaluation.Mae,
            Rmse = resolved.Evaluation.Rmse,
            Mape = resolved.Evaluation.Mape,
            HistoricalJson = JsonSerializer.Serialize(historical, JsonOptions),
            PredictionsJson = JsonSerializer.Serialize(resolved.Predictions, JsonOptions),
            Disclaimer = resolved.Disclaimer,
            CreatedAtUtc = DateTime.UtcNow
        };

        await intelligenceRepository.AddForecastRunAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await realtimeNotifier.SendJobProgressAsync(
            new JobProgressDto("forecast", jobId, request.WorkspaceId, "Completed", 100, $"Forecast ready ({resolved.ModelUsed})."),
            cancellationToken);

        await notificationService.CreateAndPushAsync(
            request.WorkspaceId,
            userId,
            "Forecast Generated",
            $"{horizon}-month {metric} forecast for '{dataset.Name}' completed using {resolved.ModelUsed} (RMSE: {resolved.Evaluation.Rmse:N2}).",
            "success",
            entity.Id,
            cancellationToken);

        return MapDto(entity, dataset.Name);
    }

    public static MlForecastResponse RunBaselineForecast(
        IReadOnlyList<ForecastHistoricalPointDto> historical,
        int horizonMonths)
    {
        var n = historical.Count;
        var values = historical.Select(h => (double)h.ActualValue).ToList();

        var splitIdx = Math.Max(2, (int)(n * 0.75));
        if (splitIdx >= n) splitIdx = n - 1;

        var trainY = values.Take(splitIdx).ToList();
        var testY = values.Skip(splitIdx).ToList();

        var (trainSlope, trainIntercept) = FitLinearRegression(trainY);
        var testPreds = Enumerable.Range(splitIdx, testY.Count)
            .Select(i => Math.Max(0.0, trainSlope * i + trainIntercept))
            .ToList();

        var mae = testY.Zip(testPreds, (a, p) => Math.Abs(a - p)).Average();
        var rmse = Math.Sqrt(testY.Zip(testPreds, (a, p) => Math.Pow(a - p, 2)).Average());
        var nonZero = testY.Zip(testPreds, (a, p) => new { a, p }).Where(x => x.a != 0).ToList();
        decimal? mape = nonZero.Count > 0
            ? Math.Round((decimal)(nonZero.Average(x => Math.Abs(x.a - x.p) / Math.Abs(x.a) * 100.0)), 2)
            : null;

        var (fullSlope, fullIntercept) = FitLinearRegression(values);
        var residuals = values.Select((v, i) => Math.Abs(v - (fullSlope * i + fullIntercept))).ToList();
        var residualStd = Math.Sqrt(residuals.Sum(r => r * r) / residuals.Count);
        var intervalBase = Math.Max(residualStd, Math.Max(mae, 1.0));

        var lastDate = DateOnly.TryParseExact(
            historical[^1].Period + "-01",
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsedLast)
            ? parsedLast
            : DateOnly.FromDateTime(DateTime.UtcNow);

        var predictions = new List<ForecastPredictedPointDto>(horizonMonths);
        for (var step = 0; step < horizonMonths; step++)
        {
            var nextDate = lastDate.AddMonths(step + 1);
            var pred = Math.Max(0.0, fullSlope * (n + step) + fullIntercept);
            var margin = 1.96 * intervalBase * Math.Sqrt(1.0 + step * 0.15);

            predictions.Add(new ForecastPredictedPointDto(
                nextDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                nextDate.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                Math.Round((decimal)pred, 2),
                Math.Round((decimal)Math.Max(0.0, pred - margin), 2),
                Math.Round((decimal)(pred + margin), 2)));
        }

        return new MlForecastResponse(
            "Linear Trend Baseline (.NET)",
            "dotnet-statistical",
            new ForecastEvaluationDto(
                splitIdx,
                testY.Count,
                Math.Round((decimal)mae, 2),
                Math.Round((decimal)rmse, 2),
                mape),
            predictions,
            "Forecasts are statistical estimates computed from a chronological train/test split and carry uncertainty.");
    }

    private static (double Slope, double Intercept) FitLinearRegression(List<double> y)
    {
        var n = y.Count;
        if (n < 2) return (0.0, y.FirstOrDefault());
        var meanX = (n - 1) / 2.0;
        var meanY = y.Average();

        double num = 0, den = 0;
        for (var i = 0; i < n; i++)
        {
            var dx = i - meanX;
            num += dx * (y[i] - meanY);
            den += dx * dx;
        }

        var slope = den == 0 ? 0.0 : num / den;
        var intercept = meanY - slope * meanX;
        return (slope, intercept);
    }

    private static string NormalizeMetric(string metric) =>
        metric.Trim().ToLowerInvariant() switch
        {
            "profit" => "Profit",
            "orders" => "Orders",
            _ => "Revenue"
        };

    private static ForecastRunDto MapDto(ForecastRun r, string datasetName)
    {
        var historical = JsonSerializer.Deserialize<List<ForecastHistoricalPointDto>>(r.HistoricalJson, JsonOptions) ?? [];
        var predictions = JsonSerializer.Deserialize<List<ForecastPredictedPointDto>>(r.PredictionsJson, JsonOptions) ?? [];

        return new ForecastRunDto(
            r.Id,
            r.DatasetId,
            datasetName,
            r.Metric,
            r.HorizonMonths,
            r.ModelUsed,
            r.Engine,
            new ForecastEvaluationDto(r.TrainSize, r.TestSize, r.Mae, r.Rmse, r.Mape),
            historical,
            predictions,
            r.Disclaimer,
            r.CreatedAtUtc);
    }
}
