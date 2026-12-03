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
public sealed class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ReportJobDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReportJobDto>>> GetAll(
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        return Ok(await reportService.GetReportsAsync(wsId, User.GetUserId(), cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ReportJobDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReportJobDto>> GetById(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        return Ok(await reportService.GetByIdAsync(id, wsId, User.GetUserId(), cancellationToken));
    }

    [HttpPost("generate")]
    [ProducesResponseType(typeof(ReportJobDto), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<ReportJobDto>> Generate(
        [FromBody] GenerateReportRequest request,
        CancellationToken cancellationToken)
    {
        var resolved = request.WorkspaceId == Guid.Empty
            ? request with { WorkspaceId = ResolveWorkspaceId(null) }
            : request;

        var job = await reportService.EnqueueReportAsync(resolved, User.GetUserId(), cancellationToken);
        return AcceptedAtAction(nameof(GetById), new { id = job.Id, workspaceId = resolved.WorkspaceId }, job);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(
        Guid id,
        [FromQuery] Guid? workspaceId,
        [FromQuery] string format = "pdf",
        CancellationToken cancellationToken = default)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        var (content, contentType, fileName) = await reportService.DownloadAsync(
            id,
            wsId,
            User.GetUserId(),
            format,
            cancellationToken);
        return File(content, contentType, fileName);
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
