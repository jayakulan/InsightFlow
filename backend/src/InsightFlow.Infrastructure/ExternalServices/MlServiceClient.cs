using System.Net.Http.Json;
using System.Text.Json;
using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsightFlow.Infrastructure.ExternalServices;

public sealed class MlServiceClient(
    HttpClient httpClient,
    IOptions<MlServiceOptions> options,
    ILogger<MlServiceClient> logger) : IMlServiceClient
{
    private readonly string _baseUrl = options.Value.BaseUrl.TrimEnd('/');
    private static readonly JsonSerializerOptions SnakeCaseJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public async Task<MlAnomalyResponse?> DetectAnomaliesAsync(
        string metricName,
        string method,
        IReadOnlyList<MlTimeSeriesPoint> points,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new
            {
                metric_name = metricName,
                method,
                contamination = 0.12,
                points = points.Select(p => new
                {
                    period = p.Period,
                    value = (double)p.Value,
                    secondary_value = p.SecondaryValue.HasValue ? (double?)p.SecondaryValue.Value : null
                })
            };

            using var response = await httpClient.PostAsJsonAsync(
                $"{_baseUrl}/api/ml/anomalies/detect",
                payload,
                SnakeCaseJson,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("ML anomaly service returned {Status}", (int)response.StatusCode);
                return null;
            }

            var raw = await response.Content.ReadFromJsonAsync<PyAnomalyResponse>(SnakeCaseJson, cancellationToken);
            if (raw is null) return null;

            return new MlAnomalyResponse(
                raw.Engine,
                raw.PointsAnalyzed,
                raw.Anomalies.Select(a => new MlDetectedAnomaly(
                    a.Period,
                    a.Metric,
                    a.AnomalyType,
                    a.Severity,
                    a.ActualValue,
                    a.ExpectedValue,
                    a.DeviationPercent,
                    a.Detector,
                    a.Explanation)).ToList());
        }
        catch (Exception ex)
        {
            logger.LogInformation("ML service unavailable for anomaly detection ({Message}); falling back to .NET statistical engine.", ex.Message);
            return null;
        }
    }

    public async Task<MlForecastResponse?> PredictForecastAsync(
        string metricName,
        int horizonMonths,
        string modelType,
        IReadOnlyList<MlTimeSeriesPoint> points,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new
            {
                metric_name = metricName,
                horizon_months = horizonMonths,
                model_type = modelType,
                points = points.Select(p => new
                {
                    period = p.Period,
                    value = (double)p.Value
                })
            };

            using var response = await httpClient.PostAsJsonAsync(
                $"{_baseUrl}/api/ml/forecast/predict",
                payload,
                SnakeCaseJson,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("ML forecast service returned {Status}", (int)response.StatusCode);
                return null;
            }

            var raw = await response.Content.ReadFromJsonAsync<PyForecastResponse>(SnakeCaseJson, cancellationToken);
            if (raw is null) return null;

            return new MlForecastResponse(
                raw.ModelUsed,
                raw.Engine,
                new ForecastEvaluationDto(
                    raw.Evaluation.TrainSize,
                    raw.Evaluation.TestSize,
                    raw.Evaluation.Mae,
                    raw.Evaluation.Rmse,
                    raw.Evaluation.Mape),
                raw.Predictions.Select(p => new ForecastPredictedPointDto(
                    p.Period,
                    p.Label,
                    p.PredictedValue,
                    p.LowerBound,
                    p.UpperBound)).ToList(),
                raw.Disclaimer);
        }
        catch (Exception ex)
        {
            logger.LogInformation("ML service unavailable for forecasting ({Message}); falling back to .NET baseline model.", ex.Message);
            return null;
        }
    }

    private sealed record PyAnomalyItem(
        string Period,
        string Metric,
        string AnomalyType,
        string Severity,
        decimal ActualValue,
        decimal ExpectedValue,
        decimal DeviationPercent,
        string Detector,
        string Explanation);

    private sealed record PyAnomalyResponse(string Engine, int PointsAnalyzed, List<PyAnomalyItem> Anomalies);

    private sealed record PyEval(int TrainSize, int TestSize, decimal Mae, decimal Rmse, decimal? Mape);
    private sealed record PyPred(string Period, string Label, decimal PredictedValue, decimal LowerBound, decimal UpperBound);
    private sealed record PyForecastResponse(string ModelUsed, string Engine, PyEval Evaluation, List<PyPred> Predictions, string Disclaimer);
}
