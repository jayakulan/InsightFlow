namespace InsightFlow.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Category { get; set; } = "info"; // info | success | warning | error
    public bool IsRead { get; set; }
    public Guid? RelatedEntityId { get; set; }

    public Workspace Workspace { get; set; } = null!;
}
