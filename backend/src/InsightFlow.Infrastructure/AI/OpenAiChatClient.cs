using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InsightFlow.Infrastructure.AI;

public sealed class OpenAiChatClient(
    HttpClient httpClient,
    IOptions<OpenAiOptions> options,
    ILogger<OpenAiChatClient> logger) : IOpenAiChatClient
{
    private readonly OpenAiOptions _options = options.Value;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<OpenAiCompletionResult> CompleteAsync(
        IReadOnlyList<OpenAiMessage> messages,
        IReadOnlyList<OpenAiToolDefinition> tools,
        bool requireJsonResponse,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new BadRequestException(
                "OpenAI API key is not configured on the backend. Set OpenAI:ApiKey in environment variables or appsettings.Development.json.");
        }

        var apiMessages = messages.Select(m => new Dictionary<string, object?>
        {
            ["role"] = m.Role,
            ["content"] = m.Content,
            ["tool_call_id"] = m.ToolCallId,
            ["tool_calls"] = m.ToolCalls?.Select(tc => new
            {
                id = tc.Id,
                type = "function",
                function = new
                {
                    name = tc.Name,
                    arguments = tc.ArgumentsJson
                }
            }).ToList()
        }.Where(kv => kv.Value is not null).ToDictionary(kv => kv.Key, kv => kv.Value)).ToList();

        var payload = new Dictionary<string, object?>
        {
            ["model"] = _options.Model,
            ["temperature"] = 0.1,
            ["messages"] = apiMessages
        };

        if (tools.Count > 0)
        {
            payload["tools"] = tools.Select(t => new
            {
                type = "function",
                function = new
                {
                    name = t.Name,
                    description = t.Description,
                    parameters = t.ParametersSchema
                }
            }).ToList();
            payload["tool_choice"] = "auto";
        }

        if (requireJsonResponse)
        {
            payload["response_format"] = new { type = "json_object" };
        }

        var endpoint = $"{_options.BaseUrl.TrimEnd('/')}/chat/completions";
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload, JsonOptions),
            Encoding.UTF8,
            "application/json");

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var responseText = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("OpenAI API returned {StatusCode}: {Body}", (int)response.StatusCode, responseText);
            throw new BadRequestException($"OpenAI request failed ({(int)response.StatusCode}). Please verify your API key and quota.");
        }

        using var doc = JsonDocument.Parse(responseText);
        var choice = doc.RootElement.GetProperty("choices")[0];
        var finishReason = choice.TryGetProperty("finish_reason", out var fr)
            ? fr.GetString() ?? "stop"
            : "stop";

        var messageEl = choice.GetProperty("message");
        var content = messageEl.TryGetProperty("content", out var contentEl) && contentEl.ValueKind == JsonValueKind.String
            ? contentEl.GetString()
            : null;

        var toolCalls = new List<OpenAiToolCall>();
        if (messageEl.TryGetProperty("tool_calls", out var toolCallsEl) && toolCallsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var tc in toolCallsEl.EnumerateArray())
            {
                var id = tc.GetProperty("id").GetString() ?? Guid.NewGuid().ToString();
                var fn = tc.GetProperty("function");
                var name = fn.GetProperty("name").GetString() ?? string.Empty;
                var args = fn.GetProperty("arguments").GetString() ?? "{}";
                toolCalls.Add(new OpenAiToolCall(id, name, args));
            }
        }

        return new OpenAiCompletionResult(content, toolCalls, finishReason);
    }
}
