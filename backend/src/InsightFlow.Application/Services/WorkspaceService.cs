using System.Text.RegularExpressions;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Workspace;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed partial class WorkspaceService(
    IWorkspaceRepository workspaceRepository,
    IUnitOfWork unitOfWork) : IWorkspaceService
{
    public async Task<IReadOnlyList<WorkspaceDto>> GetUserWorkspacesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var workspaces = await workspaceRepository.GetUserWorkspacesAsync(userId, cancellationToken);
        return workspaces
            .Select(w => MapToDto(w, userId))
            .ToList();
    }

    public async Task<WorkspaceDto> GetWorkspaceByIdAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var workspace = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new NotFoundException($"Workspace '{workspaceId}' was not found.");

        return MapToDto(workspace, userId);
    }

    public async Task<WorkspaceDto> CreateWorkspaceAsync(
        Guid userId,
        CreateWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        var baseSlug = GenerateSlug(request.Name);
        var slug = baseSlug;
        var suffix = 1;

        while (await workspaceRepository.ExistsBySlugAsync(slug, cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var workspace = new Workspace
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description?.Trim(),
            OwnerId = userId,
            Members =
            [
                new WorkspaceMember
                {
                    UserId = userId,
                    Role = WorkspaceRole.Owner
                }
            ]
        };

        await workspaceRepository.AddAsync(workspace, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(workspace, userId);
    }

    public async Task<WorkspaceDto> UpdateWorkspaceAsync(
        Guid workspaceId,
        Guid userId,
        UpdateWorkspaceRequest request,
        CancellationToken cancellationToken = default)
    {
        var workspace = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new NotFoundException($"Workspace '{workspaceId}' was not found.");

        var membership = workspace.Members.FirstOrDefault(m => m.UserId == userId);
        if (membership is null || (membership.Role != WorkspaceRole.Owner && membership.Role != WorkspaceRole.Admin))
        {
            throw new ForbiddenException("Only workspace owners or administrators can update workspace details.");
        }

        workspace.Name = request.Name.Trim();
        workspace.Description = request.Description?.Trim();
        workspace.UpdatedAtUtc = DateTime.UtcNow;

        workspaceRepository.Update(workspace);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToDto(workspace, userId);
    }

    private static WorkspaceDto MapToDto(Workspace workspace, Guid userId)
    {
        var role = workspace.Members
            .FirstOrDefault(m => m.UserId == userId)?.Role ?? WorkspaceRole.Viewer;

        return new WorkspaceDto(
            workspace.Id,
            workspace.Name,
            workspace.Slug,
            workspace.Description,
            role,
            workspace.CreatedAtUtc);
    }

    private static string GenerateSlug(string name)
    {
        var lower = name.Trim().ToLowerInvariant();
        var cleaned = NonAlphanumericRegex().Replace(lower, "-").Trim('-');
        return string.IsNullOrWhiteSpace(cleaned) ? "workspace" : cleaned;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();
}
