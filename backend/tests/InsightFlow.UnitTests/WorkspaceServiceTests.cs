using InsightFlow.Application.Common.Exceptions;
using InsightFlow.Application.DTOs.Workspace;
using InsightFlow.Application.Services;
using InsightFlow.Domain.Entities;
using InsightFlow.Domain.Enums;
using InsightFlow.Domain.Interfaces;
using Moq;
using Xunit;

namespace InsightFlow.UnitTests;

public class WorkspaceServiceTests
{
    private readonly Mock<IWorkspaceRepository> _workspaceRepoMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly WorkspaceService _sut;

    public WorkspaceServiceTests()
    {
        _sut = new WorkspaceService(_workspaceRepoMock.Object, _unitOfWorkMock.Object);
    }

    [Fact]
    public async Task CreateWorkspaceAsync_CreatesUniqueSlugAndOwnerMembership()
    {
        var userId = Guid.NewGuid();
        _workspaceRepoMock
            .SetupSequence(r => r.ExistsBySlugAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true)
            .ReturnsAsync(false);

        Workspace? captured = null;
        _workspaceRepoMock
            .Setup(r => r.AddAsync(It.IsAny<Workspace>(), It.IsAny<CancellationToken>()))
            .Callback<Workspace, CancellationToken>((w, _) => captured = w)
            .Returns(Task.CompletedTask);

        var result = await _sut.CreateWorkspaceAsync(
            userId,
            new CreateWorkspaceRequest("Acme Analytics", "Primary BI workspace"));

        Assert.NotNull(captured);
        Assert.Equal("acme-analytics-1", result.Slug);
        Assert.Equal("Acme Analytics", result.Name);
        Assert.Equal(WorkspaceRole.Owner, result.Role);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateWorkspaceAsync_ThrowsForbidden_WhenUserIsViewer()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();

        var workspace = new Workspace
        {
            Id = workspaceId,
            Name = "Existing",
            Slug = "existing",
            OwnerId = Guid.NewGuid(),
            Members =
            [
                new WorkspaceMember { WorkspaceId = workspaceId, UserId = userId, Role = WorkspaceRole.Viewer }
            ]
        };

        _workspaceRepoMock
            .Setup(r => r.GetByIdForUserAsync(workspaceId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(workspace);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.UpdateWorkspaceAsync(workspaceId, userId, new UpdateWorkspaceRequest("New Name")));
    }

    [Fact]
    public async Task GetWorkspaceByIdAsync_ThrowsNotFound_WhenNotMemberOrMissing()
    {
        var userId = Guid.NewGuid();
        var workspaceId = Guid.NewGuid();

        _workspaceRepoMock
            .Setup(r => r.GetByIdForUserAsync(workspaceId, userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Workspace?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.GetWorkspaceByIdAsync(workspaceId, userId));
    }
}
