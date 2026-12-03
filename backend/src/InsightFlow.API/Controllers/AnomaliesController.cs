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
public sealed class AnomaliesController(IAnomalyDetectionService anomalyDetectionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AnomalyEventDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AnomalyEventDto>>> GetAll(
        [FromQuery] Guid? workspaceId,
        [FromQuery] Guid? datasetId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        return Ok(await anomalyDetectionService.GetAnomaliesAsync(wsId, datasetId, User.GetUserId(), cancellationToken));
    }

    [HttpPost("analyze")]
    [ProducesResponseType(typeof(AnalyzeAnomaliesResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyzeAnomaliesResultDto>> Analyze(
        [FromBody] AnalyzeAnomaliesRequest request,
        CancellationToken cancellationToken)
    {
        var resolved = request.WorkspaceId == Guid.Empty
            ? request with { WorkspaceId = ResolveWorkspaceId(null) }
            : request;

        return Ok(await anomalyDetectionService.AnalyzeAsync(resolved, User.GetUserId(), cancellationToken));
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
