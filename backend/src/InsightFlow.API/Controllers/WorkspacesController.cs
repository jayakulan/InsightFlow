using FluentValidation;
using InsightFlow.API.Extensions;
using InsightFlow.Application.DTOs.Workspace;
using InsightFlow.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class WorkspacesController(
    IWorkspaceService workspaceService,
    IValidator<CreateWorkspaceRequest> createValidator,
    IValidator<UpdateWorkspaceRequest> updateValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WorkspaceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkspaceDto>>> GetAll(CancellationToken cancellationToken)
    {
        var workspaces = await workspaceService.GetUserWorkspacesAsync(User.GetUserId(), cancellationToken);
        return Ok(workspaces);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WorkspaceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkspaceDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var workspace = await workspaceService.GetWorkspaceByIdAsync(id, User.GetUserId(), cancellationToken);
        return Ok(workspace);
    }

    [HttpPost]
    [ProducesResponseType(typeof(WorkspaceDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<WorkspaceDto>> Create(
        [FromBody] CreateWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var created = await workspaceService.CreateWorkspaceAsync(User.GetUserId(), request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(WorkspaceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<WorkspaceDto>> Update(
        Guid id,
        [FromBody] UpdateWorkspaceRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var updated = await workspaceService.UpdateWorkspaceAsync(id, User.GetUserId(), request, cancellationToken);
        return Ok(updated);
    }
}
