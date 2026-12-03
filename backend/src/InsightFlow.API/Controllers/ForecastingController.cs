using InsightFlow.API.Extensions;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Intelligence;
using InsightFlow.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class ForecastingController(IForecastingService forecastingService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ForecastRunDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ForecastRunDto>>> GetRuns(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        return Ok(await forecastingService.GetForecastRunsAsync(wsId, datasetId, User.GetUserId(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ForecastRunDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ForecastRunDto>> GetById(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        return Ok(await forecastingService.GetByIdAsync(id, wsId, User.GetUserId(), cancellationToken));
    }

    [HttpPost("predict")]
    [ProducesResponseType(typeof(ForecastRunDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ForecastRunDto>> Predict(
        [FromBody] GenerateForecastRequest request,
        CancellationToken cancellationToken)
    {
        var resolved = request.WorkspaceId == Guid.Empty
            ? request with { WorkspaceId = ResolveWorkspaceId(null) }
            : request;

        return Ok(await forecastingService.GenerateForecastAsync(resolved, User.GetUserId(), cancellationToken));
    }

    private Guid ResolveWorkspaceId(Guid? explicitWorkspaceId)
    {
        if (explicitWorkspaceId.HasValue && explicitWorkspaceId.Value != Guid.Empty)
            return explicitWorkspaceId.Value;

        if (Request.Headers.TryGetValue("X-Workspace-Id", out var hv) &&
            Guid.TryParse(hv.FirstOrDefault(), out var hg) && hg != Guid.Empty)
            return hg;

        throw new BadRequestException("A valid workspaceId query parameter or X-Workspace-Id header is required.");
    }
}
