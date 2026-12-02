using InsightFlow.Domain.Enums;

namespace InsightFlow.Application.DTOs.Workspace;

public sealed record WorkspaceDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    WorkspaceRole Role,
    DateTime CreatedAtUtc);

public sealed record CreateWorkspaceRequest(
    string Name,
    string? Description = null);

public sealed record UpdateWorkspaceRequest(
    string Name,
    string? Description = null);
