using System.Text.Json;
using System.Text.Json.Serialization;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.AI;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;

namespace InsightFlow.Application.Services;

public sealed class AiAnalystService(
    IAnalyticsService analyticsService,
    IDatasetRepository datasetRepository,
    IWorkspaceRepository workspaceRepository,
    IChatRepository chatRepository,
    IOpenAiChatClient openAiChatClient,
    IUnitOfWork unitOfWork) : IAiAnalystService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public async Task<AiChatResponseDto> AskAsync(
        AiChatRequest request,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(request.WorkspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var dataset = await datasetRepository.GetByIdWithDetailsAsync(request.DatasetId, request.WorkspaceId, cancellationToken)
            ?? throw new NotFoundException($"Dataset '{request.DatasetId}' was not found in this workspace.");

        if (dataset.Status != DatasetStatus.Imported)
        {
            throw new BadRequestException("Please confirm & import this dataset before querying it with the AI Data Analyst.");
        }

        ChatSession session;
        var isNewSession = false;
        if (request.SessionId.HasValue && request.SessionId.Value != Guid.Empty)
        {
            session = await chatRepository.GetSessionWithMessagesAsync(
                request.SessionId.Value,
                request.WorkspaceId,
                userId,
                cancellationToken)
                ?? throw new NotFoundException("Chat session not found.");
        }
        else
        {
            isNewSession = true;
            var title = request.Question.Trim();
            if (title.Length > 72) title = title[..72] + "...";

            session = new ChatSession
            {
                WorkspaceId = request.WorkspaceId,
                DatasetId = dataset.Id,
                UserId = userId,
                Title = title,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };
            await chatRepository.AddSessionAsync(session, cancellationToken);
        }

        var userMessage = new ChatMessage
        {
            SessionId = session.Id,
            Role = "user",
            Content = request.Question.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };
        await chatRepository.AddMessageAsync(userMessage, cancellationToken);

        // Execute controlled tool-calling loop with OpenAI
        var structured = await RunToolCallingOrchestrationAsync(
            session,
            dataset,
            request.Question.Trim(),
            userId,
            cancellationToken);

        var assistantMessage = new ChatMessage
        {
            SessionId = session.Id,
            Role = "assistant",
            Content = structured.Answer,
            StructuredJson = JsonSerializer.Serialize(structured, JsonOptions),
            CreatedAtUtc = DateTime.UtcNow
        };
        await chatRepository.AddMessageAsync(assistantMessage, cancellationToken);

        if (!isNewSession)
        {
            session.UpdatedAtUtc = DateTime.UtcNow;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AiChatResponseDto(
            session.Id,
            session.Title,
            MapMessage(userMessage),
            MapMessage(assistantMessage));
    }

    public async Task<IReadOnlyList<ChatSessionSummaryDto>> GetSessionsAsync(
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var sessions = await chatRepository.GetSessionsByWorkspaceAsync(workspaceId, userId, cancellationToken);
        return sessions
            .Select(s => new ChatSessionSummaryDto(
                s.Id,
                s.WorkspaceId,
                s.DatasetId,
                s.Dataset?.Name ?? "Dataset",
                s.Title,
                s.CreatedAtUtc,
                s.UpdatedAtUtc))
            .ToList();
    }

    public async Task<ChatSessionDetailDto> GetSessionAsync(
        Guid sessionId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var session = await chatRepository.GetSessionWithMessagesAsync(sessionId, workspaceId, userId, cancellationToken)
            ?? throw new NotFoundException("Chat session not found.");

        return new ChatSessionDetailDto(
            session.Id,
            session.WorkspaceId,
            session.DatasetId,
            session.Dataset?.Name ?? "Dataset",
            session.Title,
            session.CreatedAtUtc,
            session.Messages.OrderBy(m => m.CreatedAtUtc).Select(MapMessage).ToList());
    }

    public async Task DeleteSessionAsync(
        Guid sessionId,
        Guid workspaceId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        _ = await workspaceRepository.GetByIdForUserAsync(workspaceId, userId, cancellationToken)
            ?? throw new ForbiddenException("You do not have access to this workspace.");

        var session = await chatRepository.GetSessionWithMessagesAsync(sessionId, workspaceId, userId, cancellationToken)
            ?? throw new NotFoundException("Chat session not found.");

        chatRepository.RemoveSession(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<AiStructuredPayloadDto> RunToolCallingOrchestrationAsync(
        ChatSession session,
        Dataset dataset,
        string question,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var schemaSummary = dataset.Columns
            .Where(c => !c.IsExcluded)
            .OrderBy(c => c.ColumnIndex)
            .Select(c => $"{c.Name} (type={c.DetectedType}, role={c.SemanticRole}, nulls={c.NullCount})")
            .ToList();

        var headerContext =
            $"Active Dataset: \"{dataset.Name}\" ({dataset.RowCount} rows, {dataset.ColumnCount} columns, quality={dataset.QualityScore}%).\n" +
            $"Available Columns: {string.Join("; ", schemaSummary)}.\n\n";

        var systemPrompt = headerContext + """
            You are InsightFlow AI Data Analyst, a precise enterprise business intelligence assistant.

            STRICT RULES:
            1. NEVER invent, guess, or estimate business numbers. You MUST invoke the provided analytics tools to retrieve real metrics from the dataset before answering.
            2. If the user asks about a dimension or metric that does not exist in the dataset schema, explain clearly what information is missing in "missingDataNote".
            3. Always ground your explanation in the exact numbers returned by the tools.
            4. When you have gathered all necessary tool outputs, respond ONLY with a valid JSON object matching this schema:
            {
              "answer": "Clear, insightful business answer citing exact values from tool results.",
              "keyFindings": ["Concise finding 1", "Concise finding 2"],
              "followUpQuestions": ["Relevant next question 1", "Relevant next question 2"],
              "missingDataNote": null,
              "chartRequest": {
                "chartType": "bar | line | area | pie | donut | scatter",
                "source": "monthly_trends | regions | categories | top_products | period_comparison",
                "metric": "revenue | profit | orders | margin | revenue_and_profit",
                "title": "Short descriptive chart title",
                "subtitle": "Optional subtitle"
              }
            }
            5. Set "chartRequest" to null only if a chart adds no value (e.g., a single scalar lookup without breakdown). When showing trends over time, use "line" or "area". When comparing regions/products, use "bar". When showing category share, use "donut" or "pie".
            """;

        var messages = new List<OpenAiMessage>
        {
            new("system", systemPrompt)
        };

        // Include recent conversation turns for follow-up context
        foreach (var prev in session.Messages.OrderBy(m => m.CreatedAtUtc).TakeLast(8))
        {
            messages.Add(new OpenAiMessage(prev.Role, prev.Content));
        }
        messages.Add(new OpenAiMessage("user", question));

        var tools = BuildToolDefinitions();
        var evidence = new List<ToolEvidenceDto>();
        var executionState = new ToolExecutionState();

        const int maxToolRounds = 6;
        OpenAiCompletionResult? finalCompletion = null;

        for (var round = 0; round < maxToolRounds; round++)
        {
            var completion = await openAiChatClient.CompleteAsync(
                messages,
                tools,
                requireJsonResponse: false,
                cancellationToken);

            if (completion.ToolCalls.Count == 0)
            {
                finalCompletion = completion;
                break;
            }

            messages.Add(new OpenAiMessage("assistant", completion.Content, completion.ToolCalls));

            foreach (var call in completion.ToolCalls)
            {
                var toolResultJson = await ExecuteValidatedToolAsync(
                    call,
                    dataset,
                    userId,
                    executionState,
                    cancellationToken);

                evidence.Add(new ToolEvidenceDto(call.Name, call.ArgumentsJson, toolResultJson));
                messages.Add(new OpenAiMessage("tool", toolResultJson, ToolCallId: call.Id));
            }
        }

        // Ensure strict JSON formatting on final turn if the model did not emit valid JSON yet
        var parsedModelJson = TryParseModelJson(finalCompletion?.Content);
        if (parsedModelJson is null)
        {
            messages.Add(new OpenAiMessage(
                "user",
                "Now return your final response strictly as the JSON object schema requested in the system instructions."));
            var jsonCompletion = await openAiChatClient.CompleteAsync(
                messages,
                [],
                requireJsonResponse: true,
                cancellationToken);
            parsedModelJson = TryParseModelJson(jsonCompletion.Content)
                ?? new ModelJsonOutput(
                    jsonCompletion.Content ?? "Unable to generate a structured summary from the dataset.",
                    [],
                    [],
                    null,
                    null);
        }

        var chartConfig = await BuildVerifiedChartAsync(
            parsedModelJson.ChartRequest,
            dataset,
            userId,
            executionState,
            cancellationToken);

        return new AiStructuredPayloadDto(
            Answer: parsedModelJson.Answer ?? "Analysis complete.",
            KeyFindings: parsedModelJson.KeyFindings ?? [],
            FollowUpQuestions: parsedModelJson.FollowUpQuestions ?? [],
            MissingDataNote: parsedModelJson.MissingDataNote,
            Chart: chartConfig,
            Evidence: evidence);
    }

    private async Task<string> ExecuteValidatedToolAsync(
        OpenAiToolCall call,
        Dataset dataset,
        Guid userId,
        ToolExecutionState state,
        CancellationToken cancellationToken)
    {
        try
        {
            using var doc = string.IsNullOrWhiteSpace(call.ArgumentsJson)
                ? JsonDocument.Parse("{}")
                : JsonDocument.Parse(call.ArgumentsJson);
            var root = doc.RootElement;

            var startDate = TryParseDateArg(root, "startDate");
            var endDate = TryParseDateArg(root, "endDate");
            var topN = TryParseIntArg(root, "top", 10, 1, 25);

            var query = new AnalyticsQuery(dataset.WorkspaceId, dataset.Id, startDate, endDate, topN);

            switch (call.Name)
            {
                case "GetDatasetStatistics":
                {
                    var overview = await analyticsService.GetOverviewAsync(query, userId, cancellationToken);
                    var payload = new
                    {
                        dataset.Name,
                        dataset.RowCount,
                        dataset.ColumnCount,
                        dataset.DuplicateRowCount,
                        dataset.MissingValueCount,
                        dataset.QualityScore,
                        overview.Capabilities,
                        Columns = dataset.Columns
                            .Where(c => !c.IsExcluded)
                            .OrderBy(c => c.ColumnIndex)
                            .Select(c => new
                            {
                                c.Name,
                                Type = c.DetectedType.ToString(),
                                Role = c.SemanticRole.ToString(),
                                c.NullCount,
                                c.DistinctCount
                            })
                    };
                    return JsonSerializer.Serialize(payload, JsonOptions);
                }

                case "GetTotalRevenue":
                {
                    var overview = await analyticsService.GetOverviewAsync(query, userId, cancellationToken);
                    state.LastOverview = overview;
                    return JsonSerializer.Serialize(new
                    {
                        overview.Kpis.TotalRevenue,
                        overview.Kpis.TotalOrders,
                        overview.Kpis.AverageOrderValue,
                        overview.Kpis.RevenueGrowthPercent,
                        overview.FilteredRowCount,
                        overview.AppliedStartDate,
                        overview.AppliedEndDate
                    }, JsonOptions);
                }

                case "GetTotalProfit":
                {
                    var overview = await analyticsService.GetOverviewAsync(query, userId, cancellationToken);
                    state.LastOverview = overview;
                    return JsonSerializer.Serialize(new
                    {
                        overview.Kpis.TotalProfit,
                        overview.Kpis.TotalCost,
                        overview.Kpis.TotalRevenue,
                        overview.Kpis.ProfitMarginPercent,
                        overview.Kpis.ProfitGrowthPercent,
                        overview.FilteredRowCount
                    }, JsonOptions);
                }

                case "GetTotalOrders":
                {
                    var overview = await analyticsService.GetOverviewAsync(query, userId, cancellationToken);
                    state.LastOverview = overview;
                    return JsonSerializer.Serialize(new
                    {
                        overview.Kpis.TotalOrders,
                        overview.Kpis.TotalQuantity,
                        overview.Kpis.AverageOrderValue,
                        overview.Kpis.OrdersGrowthPercent,
                        overview.FilteredRowCount
                    }, JsonOptions);
                }

                case "GetProfitMargin":
                {
                    var overview = await analyticsService.GetOverviewAsync(query, userId, cancellationToken);
                    state.LastOverview = overview;
                    return JsonSerializer.Serialize(new
                    {
                        OverallProfitMarginPercent = overview.Kpis.ProfitMarginPercent,
                        overview.Kpis.TotalRevenue,
                        overview.Kpis.TotalProfit,
                        MonthlyMargins = overview.MonthlyTrends.Select(m => new
                        {
                            m.Label,
                            m.Revenue,
                            m.Profit,
                            m.ProfitMarginPercent
                        })
                    }, JsonOptions);
                }

                case "GetSalesByMonth":
                {
                    var trends = await analyticsService.GetMonthlyTrendsAsync(query, userId, cancellationToken);
                    state.LastMonthlyTrends = trends;
                    return JsonSerializer.Serialize(trends, JsonOptions);
                }

                case "GetSalesByRegion":
                {
                    var regions = await analyticsService.GetRegionPerformanceAsync(query, userId, cancellationToken);
                    state.LastRegions = regions;
                    return JsonSerializer.Serialize(regions, JsonOptions);
                }

                case "GetCategoryPerformance":
                {
                    var categories = await analyticsService.GetCategoryPerformanceAsync(query, userId, cancellationToken);
                    state.LastCategories = categories;
                    return JsonSerializer.Serialize(categories, JsonOptions);
                }

                case "GetTopProducts":
                {
                    var products = await analyticsService.GetTopProductsAsync(query, userId, cancellationToken);
                    state.LastTopProducts = products;
                    return JsonSerializer.Serialize(products, JsonOptions);
                }

                case "ComparePeriods":
                {
                    var pAStart = TryParseDateArg(root, "periodAStart")
                        ?? throw new BadRequestException("periodAStart (yyyy-MM-dd) is required.");
                    var pAEnd = TryParseDateArg(root, "periodAEnd")
                        ?? throw new BadRequestException("periodAEnd (yyyy-MM-dd) is required.");
                    var pBStart = TryParseDateArg(root, "periodBStart")
                        ?? throw new BadRequestException("periodBStart (yyyy-MM-dd) is required.");
                    var pBEnd = TryParseDateArg(root, "periodBEnd")
                        ?? throw new BadRequestException("periodBEnd (yyyy-MM-dd) is required.");

                    var comparison = await analyticsService.ComparePeriodsAsync(
                        new PeriodCompareRequest(dataset.WorkspaceId, dataset.Id, pAStart, pAEnd, pBStart, pBEnd),
                        userId,
                        cancellationToken);
                    state.LastComparison = comparison;
                    return JsonSerializer.Serialize(comparison, JsonOptions);
                }

                default:
                    return JsonSerializer.Serialize(new { error = $"Unknown tool '{call.Name}'." }, JsonOptions);
            }
        }
        catch (Exception ex)
        {
            return JsonSerializer.Serialize(new { error = ex.Message }, JsonOptions);
        }
    }

    private async Task<AiChartConfigDto?> BuildVerifiedChartAsync(
        ModelChartRequest? request,
        Dataset dataset,
        Guid userId,
        ToolExecutionState state,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Source))
        {
            return null;
        }

        var chartType = (request.ChartType ?? "bar").Trim().ToLowerInvariant() switch
        {
            "line" or "area" or "pie" or "donut" or "scatter" => request.ChartType!.Trim().ToLowerInvariant(),
            _ => "bar"
        };

        var source = request.Source.Trim().ToLowerInvariant();
        var metric = (request.Metric ?? "revenue").Trim().ToLowerInvariant();
        var query = new AnalyticsQuery(dataset.WorkspaceId, dataset.Id, TopN: 8);

        switch (source)
        {
            case "monthly_trends":
            {
                var trends = state.LastMonthlyTrends
                    ?? state.LastOverview?.MonthlyTrends
                    ?? await analyticsService.GetMonthlyTrendsAsync(query, userId, cancellationToken);
                if (trends.Count == 0) return null;

                var categories = trends.Select(t => t.Label).ToList();
                var series = BuildSeriesForMetric(
                    metric,
                    trends.Select(t => t.Revenue).ToList(),
                    trends.Select(t => t.Profit).ToList(),
                    trends.Select(t => (decimal)t.Orders).ToList(),
                    trends.Select(t => t.ProfitMarginPercent).ToList());

                return new AiChartConfigDto(
                    chartType is "pie" or "donut" ? "line" : chartType,
                    request.Title ?? "Monthly Performance Trend",
                    request.Subtitle,
                    "Month",
                    metric == "orders" ? "Orders" : metric == "margin" ? "Margin %" : "USD ($)",
                    categories,
                    series,
                    []);
            }

            case "regions":
            {
                var regions = state.LastRegions
                    ?? state.LastOverview?.Regions
                    ?? await analyticsService.GetRegionPerformanceAsync(query, userId, cancellationToken);
                if (regions.Count == 0) return null;

                if (chartType is "pie" or "donut")
                {
                    var slices = regions.Select(r => new PieSliceDto(
                        r.Region,
                        metric == "profit" ? r.Profit : metric == "orders" ? r.Orders : r.Revenue)).ToList();
                    return new AiChartConfigDto(chartType, request.Title ?? "Regional Share", request.Subtitle, null, null, [], [], slices);
                }

                var categories = regions.Select(r => r.Region).ToList();
                var series = BuildSeriesForMetric(
                    metric,
                    regions.Select(r => r.Revenue).ToList(),
                    regions.Select(r => r.Profit).ToList(),
                    regions.Select(r => (decimal)r.Orders).ToList(),
                    regions.Select(r => r.ProfitMarginPercent).ToList());

                return new AiChartConfigDto(
                    chartType,
                    request.Title ?? "Sales by Region",
                    request.Subtitle,
                    "Region",
                    metric == "orders" ? "Orders" : "USD ($)",
                    categories,
                    series,
                    []);
            }

            case "categories":
            {
                var cats = state.LastCategories
                    ?? state.LastOverview?.Categories
                    ?? await analyticsService.GetCategoryPerformanceAsync(query, userId, cancellationToken);
                if (cats.Count == 0) return null;

                if (chartType is "pie" or "donut")
                {
                    var slices = cats.Select(c => new PieSliceDto(
                        c.Category,
                        metric == "profit" ? c.Profit : metric == "orders" ? c.Orders : c.Revenue)).ToList();
                    return new AiChartConfigDto(chartType, request.Title ?? "Category Distribution", request.Subtitle, null, null, [], [], slices);
                }

                var categories = cats.Select(c => c.Category).ToList();
                var series = BuildSeriesForMetric(
                    metric,
                    cats.Select(c => c.Revenue).ToList(),
                    cats.Select(c => c.Profit).ToList(),
                    cats.Select(c => (decimal)c.Orders).ToList(),
                    null);

                return new AiChartConfigDto(
                    chartType,
                    request.Title ?? "Category Performance",
                    request.Subtitle,
                    "Category",
                    metric == "orders" ? "Orders" : "USD ($)",
                    categories,
                    series,
                    []);
            }

            case "top_products":
            {
                var products = state.LastTopProducts
                    ?? state.LastOverview?.TopProducts
                    ?? await analyticsService.GetTopProductsAsync(query, userId, cancellationToken);
                if (products.Count == 0) return null;

                var categories = products.Select(p => p.Product).ToList();
                var series = BuildSeriesForMetric(
                    metric,
                    products.Select(p => p.Revenue).ToList(),
                    products.Select(p => p.Profit).ToList(),
                    products.Select(p => (decimal)p.Orders).ToList(),
                    products.Select(p => p.ProfitMarginPercent).ToList());

                return new AiChartConfigDto(
                    chartType is "pie" or "donut" ? "bar" : chartType,
                    request.Title ?? "Top Products",
                    request.Subtitle,
                    "Product",
                    metric == "orders" ? "Orders" : "USD ($)",
                    categories,
                    series,
                    []);
            }

            case "period_comparison":
            {
                var cmp = state.LastComparison;
                if (cmp is null) return null;

                return new AiChartConfigDto(
                    "bar",
                    request.Title ?? "Period Comparison",
                    request.Subtitle ?? $"{cmp.PeriodALabel} vs {cmp.PeriodBLabel}",
                    "Period",
                    "USD ($)",
                    [cmp.PeriodALabel, cmp.PeriodBLabel],
                    [
                        new ChartSeriesDto("Revenue", [cmp.PeriodA.TotalRevenue, cmp.PeriodB.TotalRevenue]),
                        new ChartSeriesDto("Profit", [cmp.PeriodA.TotalProfit, cmp.PeriodB.TotalProfit])
                    ],
                    []);
            }

            default:
                return null;
        }
    }

    private static List<ChartSeriesDto> BuildSeriesForMetric(
        string metric,
        List<decimal> revenue,
        List<decimal> profit,
        List<decimal> orders,
        List<decimal>? margin)
    {
        return metric switch
        {
            "profit" => [new ChartSeriesDto("Profit", profit)],
            "orders" => [new ChartSeriesDto("Orders", orders)],
            "margin" when margin is not null => [new ChartSeriesDto("Profit Margin %", margin)],
            "revenue_and_profit" => [new ChartSeriesDto("Revenue", revenue), new ChartSeriesDto("Profit", profit)],
            _ => [new ChartSeriesDto("Revenue", revenue), new ChartSeriesDto("Profit", profit)]
        };
    }

    private static IReadOnlyList<OpenAiToolDefinition> BuildToolDefinitions()
    {
        var dateRangeSchema = new
        {
            type = "object",
            properties = new
            {
                startDate = new { type = "string", description = "Optional start date filter in YYYY-MM-DD format." },
                endDate = new { type = "string", description = "Optional end date filter in YYYY-MM-DD format." }
            }
        };

        return
        [
            new("GetDatasetStatistics", "Retrieve dataset schema, columns, detected types, semantic roles, row count, data quality score, and min/max dates.", new { type = "object", properties = new { } }),
            new("GetTotalRevenue", "Calculate total revenue, order count, average order value, and revenue growth %.", dateRangeSchema),
            new("GetTotalProfit", "Calculate total profit, total cost, profit margin %, and profit growth %.", dateRangeSchema),
            new("GetTotalOrders", "Calculate total distinct order count, quantity sold, and average order value.", dateRangeSchema),
            new("GetProfitMargin", "Calculate overall profit margin % and monthly margin breakdown.", dateRangeSchema),
            new("GetSalesByMonth", "Retrieve chronological monthly revenue, profit, cost, order count, and profit margin %.", dateRangeSchema),
            new("GetSalesByRegion", "Retrieve revenue, profit, order count, and profit margin % grouped by region.", dateRangeSchema),
            new("GetCategoryPerformance", "Retrieve revenue, profit, order count, and revenue share % grouped by category.", dateRangeSchema),
            new("GetTopProducts", "Rank top performing products by revenue with profit, quantity, orders, and margin %.", new
            {
                type = "object",
                properties = new
                {
                    startDate = new { type = "string", description = "Optional start date YYYY-MM-DD" },
                    endDate = new { type = "string", description = "Optional end date YYYY-MM-DD" },
                    top = new { type = "integer", description = "Number of top products to return (1-25, default 10)." }
                }
            }),
            new("ComparePeriods", "Compare business KPIs between two exact date ranges (Period A vs Period B).", new
            {
                type = "object",
                required = new[] { "periodAStart", "periodAEnd", "periodBStart", "periodBEnd" },
                properties = new
                {
                    periodAStart = new { type = "string", description = "Baseline period start date (YYYY-MM-DD)" },
                    periodAEnd = new { type = "string", description = "Baseline period end date (YYYY-MM-DD)" },
                    periodBStart = new { type = "string", description = "Target period start date (YYYY-MM-DD)" },
                    periodBEnd = new { type = "string", description = "Target period end date (YYYY-MM-DD)" }
                }
            })
        ];
    }

    private static DateOnly? TryParseDateArg(JsonElement root, string prop)
    {
        if (!root.TryGetProperty(prop, out var el) || el.ValueKind != JsonValueKind.String)
            return null;
        var s = el.GetString();
        return DateOnly.TryParse(s, out var parsed) ? parsed : null;
    }

    private static int TryParseIntArg(JsonElement root, string prop, int fallback, int min, int max)
    {
        if (!root.TryGetProperty(prop, out var el) || el.ValueKind != JsonValueKind.Number)
            return fallback;
        return el.TryGetInt32(out var val) ? Math.Clamp(val, min, max) : fallback;
    }

    private static ModelJsonOutput? TryParseModelJson(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var trimmed = raw.Trim();
        if (trimmed.StartsWith("```"))
        {
            var firstNewline = trimmed.IndexOf('\n');
            var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
            if (firstNewline >= 0 && lastFence > firstNewline)
            {
                trimmed = trimmed[(firstNewline + 1)..lastFence].Trim();
            }
        }

        try
        {
            return JsonSerializer.Deserialize<ModelJsonOutput>(trimmed, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static ChatMessageDto MapMessage(ChatMessage m)
    {
        AiStructuredPayloadDto? structured = null;
        if (!string.IsNullOrWhiteSpace(m.StructuredJson))
        {
            try
            {
                structured = JsonSerializer.Deserialize<AiStructuredPayloadDto>(m.StructuredJson, JsonOptions);
            }
            catch
            {
                structured = null;
            }
        }

        return new ChatMessageDto(m.Id, m.Role, m.Content, structured, m.CreatedAtUtc);
    }

    private sealed class ToolExecutionState
    {
        public AnalyticsOverviewDto? LastOverview { get; set; }
        public IReadOnlyList<MonthlyTrendPointDto>? LastMonthlyTrends { get; set; }
        public IReadOnlyList<RegionPerformanceDto>? LastRegions { get; set; }
        public IReadOnlyList<CategoryPerformanceDto>? LastCategories { get; set; }
        public IReadOnlyList<ProductPerformanceDto>? LastTopProducts { get; set; }
        public PeriodCompareResultDto? LastComparison { get; set; }
    }

    private sealed record ModelChartRequest(
        string? ChartType,
        string? Source,
        string? Metric,
        string? Title,
        string? Subtitle);

    private sealed record ModelJsonOutput(
        string? Answer,
        IReadOnlyList<string>? KeyFindings,
        IReadOnlyList<string>? FollowUpQuestions,
        string? MissingDataNote,
        ModelChartRequest? ChartRequest);
}
