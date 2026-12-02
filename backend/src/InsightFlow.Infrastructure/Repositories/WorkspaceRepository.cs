using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Interfaces;
using InsightFlow.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace InsightFlow.Infrastructure.Repositories;

public sealed class WorkspaceRepository(InsightFlowDbContext dbContext) : IWorkspaceRepository
{
    public async Task<IReadOnlyList<Workspace>> GetUserWorkspacesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Workspaces
            .Include(w => w.Members)
            .Where(w => w.Members.Any(m => m.UserId == userId))
            .OrderBy(w => w.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<Workspace?> GetByIdForUserAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Workspaces
            .Include(w => w.Members)
            .FirstOrDefaultAsync(
                w => w.Id == workspaceId && w.Members.Any(m => m.UserId == userId),
                cancellationToken);
    }

    public async Task<bool> ExistsBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.Workspaces
            .AnyAsync(w => w.Slug == slug, cancellationToken);
    }

    public async Task AddAsync(Workspace workspace, CancellationToken cancellationToken = default)
    {
        await dbContext.Workspaces.AddAsync(workspace, cancellationToken);
    }

    public void Update(Workspace workspace)
    {
        dbContext.Workspaces.Update(workspace);
    }
}
