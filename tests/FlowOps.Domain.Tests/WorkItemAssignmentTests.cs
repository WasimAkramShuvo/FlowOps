using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;

namespace FlowOps.Domain.Tests;

public class WorkItemAssignmentTests
{
    private static WorkItem CreateWorkItem()
    {
        return new WorkItem(
            "Implement assignment",
            "Assign work items to users",
            WorkItemPriority.Medium);
    }

    [Fact]
    public void AssignTo_Should_Assign_User()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var userId = Guid.NewGuid();

        // Act
        workItem.AssignTo(userId);

        // Assert
        Assert.Equal(userId, workItem.AssignedToUserId);
    }

    [Fact]
    public void AssignTo_Should_Throw_When_UserId_Is_Empty()
    {
        // Arrange
        var workItem = CreateWorkItem();

        // Act & Assert
        Assert.Throws<ArgumentException>(
            () => workItem.AssignTo(Guid.Empty));

        Assert.Null(workItem.AssignedToUserId);
    }

    [Fact]
    public void AssignTo_Should_Replace_Existing_User()
    {
        // Arrange
        var workItem = CreateWorkItem();

        var firstUserId = Guid.NewGuid();
        var secondUserId = Guid.NewGuid();

        workItem.AssignTo(firstUserId);

        // Act
        workItem.AssignTo(secondUserId);

        // Assert
        Assert.Equal(secondUserId, workItem.AssignedToUserId);
    }

    [Fact]
    public void AssignTo_Should_Not_Update_Timestamp_When_User_Is_Same()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var userId = Guid.NewGuid();

        workItem.AssignTo(userId);

        var previousUpdatedAt = workItem.UpdatedAt;

        // Act
        workItem.AssignTo(userId);

        // Assert
        Assert.Equal(userId, workItem.AssignedToUserId);
        Assert.Equal(previousUpdatedAt, workItem.UpdatedAt);
    }

    [Fact]
    public void Unassign_Should_Remove_Assigned_User()
    {
        // Arrange
        var workItem = CreateWorkItem();

        workItem.AssignTo(Guid.NewGuid());

        // Act
        workItem.Unassign();

        // Assert
        Assert.Null(workItem.AssignedToUserId);
    }

    [Fact]
    public void Unassign_Should_Not_Update_Timestamp_When_Already_Unassigned()
    {
        // Arrange
        var workItem = CreateWorkItem();

        var previousUpdatedAt = workItem.UpdatedAt;

        // Act
        workItem.Unassign();

        // Assert
        Assert.Null(workItem.AssignedToUserId);
        Assert.Equal(previousUpdatedAt, workItem.UpdatedAt);
    }

    [Fact]
    public void AssignTo_Should_Update_Timestamp()
    {
        // Arrange
        var workItem = CreateWorkItem();
        var before = DateTime.UtcNow;

        // Act
        workItem.AssignTo(Guid.NewGuid());

        var after = DateTime.UtcNow;

        // Assert
        Assert.NotNull(workItem.UpdatedAt);

        Assert.InRange(
            workItem.UpdatedAt.Value,
            before,
            after);
    }

    [Fact]
    public void Unassign_Should_Update_Timestamp()
    {
        // Arrange
        var workItem = CreateWorkItem();

        workItem.AssignTo(Guid.NewGuid());

        var before = DateTime.UtcNow;

        // Act
        workItem.Unassign();

        var after = DateTime.UtcNow;

        // Assert
        Assert.NotNull(workItem.UpdatedAt);

        Assert.InRange(
            workItem.UpdatedAt.Value,
            before,
            after);
    }
}