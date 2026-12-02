using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Interfaces;
using InsightFlow.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace InsightFlow.Infrastructure.Repositories;

public sealed class ChatRepository(InsightFlowDbContext dbContext) : IChatRepository
{
    public async Task<IReadOnlyList<ChatSession>> GetSessionsByWorkspaceAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ChatSessions
            .Include(s => s.Dataset)
            .Where(s => s.WorkspaceId == workspaceId && s.UserId == userId)
            .OrderByDescending(s => s.UpdatedAtUtc ?? s.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<ChatSession?> GetSessionWithMessagesAsync(
        Guid sessionId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ChatSessions
            .Include(s => s.Dataset)
            .Include(s => s.Messages)
            .FirstOrDefaultAsync(
                s => s.Id == sessionId && s.WorkspaceId == workspaceId && s.UserId == userId,
                cancellationToken);
    }

    public async Task AddSessionAsync(ChatSession session, CancellationToken cancellationToken = default)
    {
        await dbContext.ChatSessions.AddAsync(session, cancellationToken);
    }

    public async Task AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        await dbContext.ChatMessages.AddAsync(message, cancellationToken);
    }

    public void RemoveSession(ChatSession session)
    {
        dbContext.ChatSessions.Remove(session);
    }
}
