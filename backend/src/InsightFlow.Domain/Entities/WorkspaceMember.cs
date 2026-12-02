using InsightFlow.Domain.Enums;

namespace InsightFlow.Domain.Entities;

public class WorkspaceMember : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public WorkspaceRole Role { get; set; } = WorkspaceRole.Viewer;

    public Workspace Workspace { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
