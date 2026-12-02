
using FlowOps.Application.DTOs.Users;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Services;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using Moq;

namespace FlowOps.Application.Tests.Services;

public class WorkItemAssignmentServiceTests
{
    private readonly Mock<IWorkItemRepository> _repositoryMock;
    private readonly Mock<IUserService> _userServiceMock;
    private readonly WorkItemService _service;

    public WorkItemAssignmentServiceTests()
    {
        _repositoryMock = new Mock<IWorkItemRepository>();
        _userServiceMock = new Mock<IUserService>();

        _service = new WorkItemService(
            _repositoryMock.Object,
            _userServiceMock.Object);
    }

    private static WorkItem CreateWorkItem()
    {
        return new WorkItem(
            "Implement work item assignment",
            "Assign work items to users",
            WorkItemPriority.Medium);
    }

    private void SetupExistingWorkItem(WorkItem workItem)
    {
        _repositoryMock
            .Setup(repo => repo.GetByIdAsync(
                workItem.Id,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(workItem);
    }

    private void SetupExistingUser(Guid userId)
    {
        _userServiceMock
            .Setup(service => service.GetByIdAsync(
                userId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new UserResponse
            {
                Id = userId,
                Email = "member@flowops.local"
            });
    }

    [Fact]
    public async Task AssignAsync_Should_Assign_User_When_Found()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var userId = Guid.NewGuid();

        SetupExistingWorkItem(workItem);
        SetupExistingUser(userId);

        // Act
        var result = await _service.AssignAsync(
            workItem.Id,
            userId);

        // Assert
        Assert.True(result);
        Assert.Equal(userId, workItem.AssignedToUserId);
        Assert.NotNull(workItem.UpdatedAt);

        _repositoryMock.Verify(
            repo => repo.Update(workItem),
            Times.Once);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AssignAsync_Should_Throw_When_UserId_Is_Empty()
    {
        // Arrange
        var workItemId = Guid.NewGuid();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => _service.AssignAsync(
                workItemId,
                Guid.Empty));

        _repositoryMock.Verify(
            repo => repo.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AssignAsync_Should_Return_False_When_WorkItem_NotFound()
    {
        // Arrange
        var workItemId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        _repositoryMock
            .Setup(repo => repo.GetByIdAsync(
                workItemId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkItem?)null);

        // Act
        var result = await _service.AssignAsync(
            workItemId,
            userId);

        // Assert
        Assert.False(result);

        _userServiceMock.Verify(
            service => service.GetByIdAsync(
                It.IsAny<Guid>(),
                It.IsAny<CancellationToken>()),
            Times.Never);

        _repositoryMock.Verify(
            repo => repo.Update(It.IsAny<WorkItem>()),
            Times.Never);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AssignAsync_Should_Throw_When_User_NotFound()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var userId = Guid.NewGuid();

        SetupExistingWorkItem(workItem);

        _userServiceMock
            .Setup(service => service.GetByIdAsync(
                userId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((UserResponse?)null);

        // Act & Assert
        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => _service.AssignAsync(
                workItem.Id,
                userId));

        Assert.Null(workItem.AssignedToUserId);

        _repositoryMock.Verify(
            repo => repo.Update(It.IsAny<WorkItem>()),
            Times.Never);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task AssignAsync_Should_Reassign_To_Another_User()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var originalUserId = Guid.NewGuid();
        var newUserId = Guid.NewGuid();

        workItem.AssignTo(originalUserId);

        SetupExistingWorkItem(workItem);
        SetupExistingUser(newUserId);

        // Act
        var result = await _service.AssignAsync(
            workItem.Id,
            newUserId);

        // Assert
        Assert.True(result);
        Assert.Equal(newUserId, workItem.AssignedToUserId);
        Assert.NotEqual(originalUserId, workItem.AssignedToUserId);

        _repositoryMock.Verify(
            repo => repo.Update(workItem),
            Times.Once);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UnassignAsync_Should_Remove_Assigned_User()
    {
        // Arrange
        var workItem = CreateWorkItem();

        workItem.AssignTo(Guid.NewGuid());

        SetupExistingWorkItem(workItem);

        // Act
        var result = await _service.UnassignAsync(
            workItem.Id);

        // Assert
        Assert.True(result);
        Assert.Null(workItem.AssignedToUserId);
        Assert.NotNull(workItem.UpdatedAt);

        _repositoryMock.Verify(
            repo => repo.Update(workItem),
            Times.Once);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UnassignAsync_Should_Return_False_When_WorkItem_NotFound()
    {
        // Arrange
        var workItemId = Guid.NewGuid();

        _repositoryMock
            .Setup(repo => repo.GetByIdAsync(
                workItemId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkItem?)null);

        // Act
        var result = await _service.UnassignAsync(
            workItemId);

        // Assert
        Assert.False(result);

        _repositoryMock.Verify(
            repo => repo.Update(It.IsAny<WorkItem>()),
            Times.Never);

        _repositoryMock.Verify(
            repo => repo.SaveChangesAsync(
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByIdAsync_Should_Return_AssignedToUserId()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var userId = Guid.NewGuid();

        workItem.AssignTo(userId);

        SetupExistingWorkItem(workItem);

        // Act
        var result = await _service.GetByIdAsync(
            workItem.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(workItem.Id, result.Id);
        Assert.Equal(userId, result.AssignedToUserId);
    }
}
