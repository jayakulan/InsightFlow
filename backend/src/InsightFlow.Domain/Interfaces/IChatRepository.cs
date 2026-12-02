using InsightFlow.Domain.Entities;

namespace InsightFlow.Domain.Interfaces;

public interface IChatRepository
{
    Task<IReadOnlyList<ChatSession>> GetSessionsByWorkspaceAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ChatSession?> GetSessionWithMessagesAsync(
        Guid sessionId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task AddSessionAsync(ChatSession session, CancellationToken cancellationToken = default);
    Task AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default);
    void RemoveSession(ChatSession session);
}
