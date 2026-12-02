namespace InsightFlow.Domain.Entities;

public class ChatSession : BaseEntity
{
    public Guid WorkspaceId { get; set; }
    public Guid DatasetId { get; set; }
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;

    public Workspace Workspace { get; set; } = null!;
    public Dataset Dataset { get; set; } = null!;
    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
