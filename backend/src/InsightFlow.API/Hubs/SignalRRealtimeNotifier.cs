using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace InsightFlow.API.Hubs;

public sealed class SignalRRealtimeNotifier(IHubContext<NotificationHub> hubContext) : IRealtimeNotifier
{
    public Task SendJobProgressAsync(JobProgressDto progress, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients
            .Group($"workspace:{progress.WorkspaceId}")
            .SendAsync("JobProgress", progress, cancellationToken);
    }

    public Task SendNotificationAsync(Guid userId, NotificationDto notification, CancellationToken cancellationToken = default)
    {
        return hubContext.Clients
            .Group($"user:{userId}")
            .SendAsync("NotificationReceived", notification, cancellationToken);
    }
}
