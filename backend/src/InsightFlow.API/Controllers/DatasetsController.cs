using FluentValidation;
using InsightFlow.API.Extensions;
using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Dataset;
using InsightFlow.Application.Interfaces;
using InsightFlow.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class DatasetsController(
    IDatasetService datasetService,
    IValidator<UpdateDatasetColumnsRequest> updateColumnsValidator) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DatasetSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DatasetSummaryDto>>> GetAll(
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        var datasets = await datasetService.GetWorkspaceDatasetsAsync(
            resolvedWorkspaceId,
            User.GetUserId(),
            cancellationToken);
        return Ok(datasets);
    }

    [HttpPost("upload")]
    [RequestSizeLimit(DatasetService.MaxFileSizeBytes + 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(DatasetDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<DatasetDetailDto>> Upload(
        [FromForm] IFormFile file,
        [FromForm] Guid? workspaceId,
        [FromForm] string? name,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BadRequestException("Please select a non-empty CSV or Excel file.");
        }

        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        await using var stream = file.OpenReadStream();

        var created = await datasetService.UploadAsync(
            new UploadDatasetInput(
                resolvedWorkspaceId,
                User.GetUserId(),
                name,
                file.FileName,
                file.Length,
                stream),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = created.Id, workspaceId = resolvedWorkspaceId }, created);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DatasetDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DatasetDetailDto>> GetById(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        var dataset = await datasetService.GetByIdAsync(id, resolvedWorkspaceId, User.GetUserId(), cancellationToken);
        return Ok(dataset);
    }

    [HttpGet("{id:guid}/preview")]
    [ProducesResponseType(typeof(DatasetPreviewDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DatasetPreviewDto>> Preview(
        Guid id,
        [FromQuery] Guid? workspaceId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        var preview = await datasetService.GetPreviewAsync(
            id,
            resolvedWorkspaceId,
            User.GetUserId(),
            page,
            pageSize,
            cancellationToken);
        return Ok(preview);
    }

    [HttpGet("{id:guid}/quality")]
    [ProducesResponseType(typeof(DatasetQualityReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DatasetQualityReportDto>> Quality(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        var report = await datasetService.GetQualityReportAsync(
            id,
            resolvedWorkspaceId,
            User.GetUserId(),
            cancellationToken);
        return Ok(report);
    }

    [HttpPut("{id:guid}/columns")]
    [ProducesResponseType(typeof(DatasetDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DatasetDetailDto>> UpdateColumns(
        Guid id,
        [FromBody] UpdateDatasetColumnsRequest request,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        await updateColumnsValidator.ValidateAndThrowAsync(request, cancellationToken);
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        var updated = await datasetService.UpdateColumnsAsync(
            id,
            resolvedWorkspaceId,
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id:guid}/import")]
    [ProducesResponseType(typeof(DatasetDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DatasetDetailDto>> ConfirmImport(
        Guid id,
        [FromBody] ConfirmDatasetImportRequest? request,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        var imported = await datasetService.ConfirmImportAsync(
            id,
            resolvedWorkspaceId,
            User.GetUserId(),
            request ?? new ConfirmDatasetImportRequest(false),
            cancellationToken);
        return Ok(imported);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(
        Guid id,
        [FromQuery] Guid? workspaceId,
        CancellationToken cancellationToken)
    {
        var resolvedWorkspaceId = ResolveWorkspaceId(workspaceId);
        await datasetService.DeleteAsync(id, resolvedWorkspaceId, User.GetUserId(), cancellationToken);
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
