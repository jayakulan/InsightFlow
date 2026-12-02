using FluentValidation;
using InsightFlow.API.Extensions;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Analytics;
using InsightFlow.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class AnalyticsController(
    IAnalyticsService analyticsService,
    IValidator<PeriodCompareRequest> compareValidator) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType(typeof(AnalyticsOverviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyticsOverviewDto>> Overview(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] int top = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyticsQuery(ResolveWorkspaceId(workspaceId), datasetId, startDate, endDate, top);
        var result = await analyticsService.GetOverviewAsync(query, User.GetUserId(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("revenue")]
    [ProducesResponseType(typeof(IReadOnlyList<MonthlyTrendPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MonthlyTrendPointDto>>> Revenue(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyticsQuery(ResolveWorkspaceId(workspaceId), datasetId, startDate, endDate);
        return Ok(await analyticsService.GetMonthlyTrendsAsync(query, User.GetUserId(), cancellationToken));
    }

    [HttpGet("profit")]
    [ProducesResponseType(typeof(IReadOnlyList<MonthlyTrendPointDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MonthlyTrendPointDto>>> Profit(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyticsQuery(ResolveWorkspaceId(workspaceId), datasetId, startDate, endDate);
        return Ok(await analyticsService.GetMonthlyTrendsAsync(query, User.GetUserId(), cancellationToken));
    }

    [HttpGet("products")]
    [ProducesResponseType(typeof(IReadOnlyList<ProductPerformanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductPerformanceDto>>> Products(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        [FromQuery] int top = 10,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyticsQuery(ResolveWorkspaceId(workspaceId), datasetId, startDate, endDate, top);
        return Ok(await analyticsService.GetTopProductsAsync(query, User.GetUserId(), cancellationToken));
    }

    [HttpGet("regions")]
    [ProducesResponseType(typeof(IReadOnlyList<RegionPerformanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<RegionPerformanceDto>>> Regions(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyticsQuery(ResolveWorkspaceId(workspaceId), datasetId, startDate, endDate);
        return Ok(await analyticsService.GetRegionPerformanceAsync(query, User.GetUserId(), cancellationToken));
    }

    [HttpGet("categories")]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryPerformanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryPerformanceDto>>> Categories(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate,
        CancellationToken cancellationToken = default)
    {
        var query = new AnalyticsQuery(ResolveWorkspaceId(workspaceId), datasetId, startDate, endDate);
        return Ok(await analyticsService.GetCategoryPerformanceAsync(query, User.GetUserId(), cancellationToken));
    }

    [HttpPost("compare")]
    [ProducesResponseType(typeof(PeriodCompareResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PeriodCompareResultDto>> Compare(
        [FromBody] PeriodCompareRequest request,
        CancellationToken cancellationToken = default)
    {
        var resolvedRequest = request.WorkspaceId == Guid.Empty
            ? request with { WorkspaceId = ResolveWorkspaceId(null) }
            : request;

        await compareValidator.ValidateAndThrowAsync(resolvedRequest, cancellationToken);
        var result = await analyticsService.ComparePeriodsAsync(resolvedRequest, User.GetUserId(), cancellationToken);
        return Ok(result);
    }

    private Guid ResolveWorkspaceId(Guid? explicitWorkspaceId)
    {
        if (explicitWorkspaceId.HasValue && explicitWorkspaceId.Value != Guid.Empty)
        {
            return explicitWorkspaceId.Value;
        }

        if (Request.Headers.TryGetValue("X-Workspace-Id", out var headerValue) &&
            Guid.TryParse(headerValue.FirstOrDefault(), out var headerGuid) &&
            headerGuid != Guid.Empty)
        {
            return headerGuid;
        }

        throw new BadRequestException("A valid workspaceId query parameter or X-Workspace-Id header is required.");
    }
}
