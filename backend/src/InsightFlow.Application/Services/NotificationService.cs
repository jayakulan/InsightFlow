using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed class NotificationService(
    IIntelligenceRepository intelligenceRepository,
    IWorkspaceRepository workspaceRepository,
    IRealtimeNotifier realtimeNotifier,
    IUnitOfWork unitOfWork) : INotificationService
{
    public async Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken);
        var items = await intelligenceRepository.GetNotificationsAsync(workspaceId, userId, 30, cancellationToken);
        return items.Select(MapDto).ToList();
    }

    public async Task MarkReadAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        var item = await intelligenceRepository.GetNotificationByIdAsync(id, userId, cancellationToken);
        if (item is null) return;
        item.IsRead = true;
        item.UpdatedAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkAllReadAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default)
    {
        await intelligenceRepository.MarkAllNotificationsReadAsync(workspaceId, userId, cancellationToken);
    }

    public async Task<NotificationDto> CreateAndPushAsync(
        Guid workspaceId,
        Guid userId,
        string title,
        string message,
        string category,
        Guid? relatedEntityId = null,
        CancellationToken cancellationToken = default)
    {
        var entity = new Notification
        {
            WorkspaceId = workspaceId,
            UserId = userId,
            Title = title,
            Message = message,
            Category = category,
            IsRead = false,
            RelatedEntityId = relatedEntityId,
            CreatedAtUtc = DateTime.UtcNow
        };

        await intelligenceRepository.AddNotificationAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = MapDto(entity);
        await realtimeNotifier.SendNotificationAsync(userId, dto, cancellationToken);
        return dto;
    }

    private static NotificationDto MapDto(Notification n) =>
        new(n.Id, n.WorkspaceId, n.Title, n.Message, n.Category, n.IsRead, n.RelatedEntityId, n.CreatedAtUtc);
}
