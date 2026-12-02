using InsightFlow.Application.DTOs.AI;

namespace InsightFlow.Application.Interfaces;

public interface IAiAnalystService
{
    Task<AiChatResponseDto> AskAsync(
        AiChatRequest request,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ChatSessionSummaryDto>> GetSessionsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<ChatSessionDetailDto> GetSessionAsync(
        Guid sessionId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task DeleteSessionAsync(
        Guid sessionId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
