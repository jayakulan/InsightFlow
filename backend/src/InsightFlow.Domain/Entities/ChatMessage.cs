namespace InsightFlow.Domain.Entities;

public class ChatMessage : BaseEntity
{
    public Guid SessionId { get; set; }
    public string Role { get; set; } = "user"; // "user" | "assistant"
    public string Content { get; set; } = string.Empty;
    public string? StructuredJson { get; set; }

    public ChatSession Session { get; set; } = null!;
}
