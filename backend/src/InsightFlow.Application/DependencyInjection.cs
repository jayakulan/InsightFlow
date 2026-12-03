using FluentValidation;
using InsightFlow.Application.Interfaces;
using InsightFlow.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace InsightFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<IDatasetService, DatasetService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IAiAnalystService, AiAnalystService>();
        services.AddScoped<IAnomalyDetectionService, AnomalyDetectionService>();
        services.AddScoped<IForecastingService, ForecastingService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<INotificationService, NotificationService>();
        return services;
    }
}
