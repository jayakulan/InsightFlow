using InsightFlow.Application.DTOs.Workspace;

namespace InsightFlow.Application.Interfaces;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceDto>> GetUserWorkspacesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<WorkspaceDto> GetWorkspaceByIdAsync(Guid workspaceId, Guid userId, CancellationToken cancellationToken = default);
    Task<WorkspaceDto> CreateWorkspaceAsync(Guid userId, CreateWorkspaceRequest request, CancellationToken cancellationToken = default);
    Task<WorkspaceDto> UpdateWorkspaceAsync(Guid workspaceId, Guid userId, UpdateWorkspaceRequest request, CancellationToken cancellationToken = default);
}
