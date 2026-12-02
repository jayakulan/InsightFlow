using FluentValidation;
using InsightFlow.API.Extensions;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.AI;
using InsightFlow.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class AiController(
    IAiAnalystService aiAnalystService,
    IValidator<AiChatRequest> chatValidator) : ControllerBase
{
    [HttpPost("chat")]
    [ProducesResponseType(typeof(AiChatResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AiChatResponseDto>> Chat(
        [FromBody] AiChatRequest request,
        CancellationToken cancellationToken)
    {
        var resolvedRequest = request.WorkspaceId == Guid.Empty
            ? request with { WorkspaceId = ResolveWorkspaceId(null) }
            : request;

        await chatValidator.ValidateAndThrowAsync(resolvedRequest, cancellationToken);
        var response = await aiAnalystService.AskAsync(resolvedRequest, User.GetUserId(), cancellationToken);
        return Ok(response);
    }

    [HttpGet("sessions")]
    [ProducesResponseType(typeof(IReadOnlyList<ChatSessionSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ChatSessionSummaryDto>>> GetSessions(
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        return Ok(await aiAnalystService.GetSessionsAsync(resolvedWorkspaceId, User.GetUserId(), cancellationToken));
    }

    [HttpGet("sessions/{id:guid}")]
    [ProducesResponseType(typeof(ChatSessionDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ChatSessionDetailDto>> GetSession(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        return Ok(await aiAnalystService.GetSessionAsync(id, resolvedWorkspaceId, User.GetUserId(), cancellationToken));
    }

    [HttpDelete("sessions/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSession(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        await aiAnalystService.DeleteSessionAsync(id, resolvedWorkspaceId, User.GetUserId(), cancellationToken);
        return NoContent();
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
