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
public sealed class NotificationsController(INotificationService notificationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<NotificationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<NotificationDto>>> GetAll(
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        return Ok(await notificationService.GetNotificationsAsync(wsId, User.GetUserId(), cancellationToken));
    }

    [HttpPost("{id:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
    {
        await notificationService.MarkReadAsync(id, User.GetUserId(), cancellationToken);
        return NoContent();
    }

    [HttpPost("read-all")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAllRead(
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var wsId = ResolveWorkspaceId(workspaceId);
        await notificationService.MarkAllReadAsync(wsId, User.GetUserId(), cancellationToken);
        return NoContent();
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
