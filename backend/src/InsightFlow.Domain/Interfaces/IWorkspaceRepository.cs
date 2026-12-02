using InsightFlow.Domain.Entities;

namespace InsightFlow.Domain.Interfaces;

public interface IWorkspaceRepository
{
    Task<IReadOnlyList<Workspace>> GetUserWorkspacesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Workspace?> GetByIdForUserAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
    Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task AddAsync(Workspace workspace, CancellationToken cancellationToken = default);
    void Update(Workspace workspace);
}
