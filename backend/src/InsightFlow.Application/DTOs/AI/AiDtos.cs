namespace InsightFlow.Application.DTOs.AI;

public sealed record AiChatRequest(
    Guid WorkspaceId,
    Guid DatasetId,
    Guid? SessionId,
    string Question);

public sealed record ToolEvidenceDto(
    string ToolName,
    string ArgumentsJson,
    string ResultJson);

public sealed record ChartSeriesDto(
    string Name,
    IReadOnlyList<decimal> Data);

public sealed record PieSliceDto(
    string Name,
    decimal Value);

public sealed record AiChartConfigDto(
    string ChartType, // bar | line | area | pie | donut | scatter
    string Title,
    string? Subtitle,
    string? XAxisLabel,
    string? YAxisLabel,
    IReadOnlyList<string> Categories,
    IReadOnlyList<ChartSeriesDto> Series,
    IReadOnlyList<PieSliceDto> PieData);

public sealed record AiStructuredPayloadDto(
    string Answer,
    IReadOnlyList<string> KeyFindings,
    IReadOnlyList<string> FollowUpQuestions,
    string? MissingDataNote,
    AiChartConfigDto? Chart,
    IReadOnlyList<ToolEvidenceDto> Evidence);

public sealed record ChatMessageDto(
    Guid Id,
    string Role,
    string Content,
    AiStructuredPayloadDto? Structured,
    DateTime CreatedAtUtc);

public sealed record ChatSessionSummaryDto(
    Guid Id,
    Guid WorkspaceId,
    Guid DatasetId,
    string DatasetName,
    string Title,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

public sealed record ChatSessionDetailDto(
    Guid Id,
    Guid WorkspaceId,
    Guid DatasetId,
    string DatasetName,
    string Title,
    DateTime CreatedAtUtc,
    IReadOnlyList<ChatMessageDto> Messages);

public sealed record AiChatResponseDto(
    Guid SessionId,
    string SessionTitle,
    ChatMessageDto UserMessage,
    ChatMessageDto AssistantMessage);
