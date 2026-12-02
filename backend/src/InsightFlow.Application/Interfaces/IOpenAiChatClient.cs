namespace InsightFlow.Application.Interfaces;

public sealed record OpenAiToolDefinition(
    string Name,
    string Description,
    object ParametersSchema);

public sealed record OpenAiToolCall(
    string Id,
    string Name,
    string ArgumentsJson);

public sealed record OpenAiMessage(
    string Role,
    string? Content = null,
    IReadOnlyList<OpenAiToolCall>? ToolCalls = null,
    string? ToolCallId = null);

public sealed record OpenAiCompletionResult(
    string? Content,
    IReadOnlyList<OpenAiToolCall> ToolCalls,
    string FinishReason);

public interface IOpenAiChatClient
{
    Task<OpenAiCompletionResult> CompleteAsync(
        IReadOnlyList<OpenAiMessage> messages,
        IReadOnlyList<OpenAiToolDefinition> tools,
        bool requireJsonResponse,
        CancellationToken cancellationToken = default);
}
