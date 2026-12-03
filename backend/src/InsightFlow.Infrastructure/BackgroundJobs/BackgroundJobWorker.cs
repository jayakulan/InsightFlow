using InsightFlow.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InsightFlow.Infrastructure.BackgroundJobs;

public sealed class BackgroundJobWorker(
    IBackgroundJobQueue jobQueue,
    IServiceScopeFactory scopeFactory,
    ILogger<BackgroundJobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("InsightFlow BackgroundJobWorker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var workItem = await jobQueue.DequeueAsync(stoppingToken);
                using var scope = scopeFactory.CreateScope();
                await workItem(scope.ServiceProvider, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled error executing queued background job.");
            }
        }
    }
}
