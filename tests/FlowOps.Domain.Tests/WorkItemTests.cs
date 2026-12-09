using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;

namespace FlowOps.Domain.Tests
{
    public class WorkItemTests
    {
        [Fact]
        public void Constructor_Should_Create_WorkItem_With_Correct_Values()
        {
            // Arrange
            string title = "Implement unit tests";
            string description = "Test FlowOps domain entities";
            var priority = WorkItemPriority.Medium;

            // Act
            var workItem = new WorkItem(
                title,
                description,
                priority);

            // Assert
            Assert.NotEqual(Guid.Empty, workItem.Id);
            Assert.Equal(title, workItem.Title);
            Assert.Equal(description, workItem.Description);
            Assert.Equal(priority, workItem.Priority);
            Assert.Equal(WorkItemStatus.Todo, workItem.Status);
            Assert.Null(workItem.UpdatedAt);
        }

        [Fact]
        public void Constructor_Should_Throw_When_Title_Is_Empty()
        {
            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new WorkItem(
                    "",
                    "Test description",
                    WorkItemPriority.Medium));
        }

        [Fact]
        public void Constructor_Should_Throw_When_Title_Exceeds_200_Characters()
        {
            // Arrange
            string title = new string('A', 201);

            // Act & Assert
            Assert.Throws<ArgumentException>(() =>
                new WorkItem(
                    title,
                    "Test description",
                    WorkItemPriority.Medium));
        }

        [Fact]
        public void Constructor_Should_Trim_Title()
        {
            // Act
            var workItem = new WorkItem(
                "  Implement testing  ",
                null,
                WorkItemPriority.High);

            // Assert
            Assert.Equal("Implement testing", workItem.Title);
        }

        [Fact]
        public void ChangeStatus_Should_Update_Status_And_UpdatedAt()
        {
            // Arrange
            var workItem = new WorkItem(
                "Implement testing",
                null,
                WorkItemPriority.Medium);

            // Act
            workItem.ChangeStatus(WorkItemStatus.InProgress);

            // Assert
            Assert.Equal(WorkItemStatus.InProgress, workItem.Status);
            Assert.NotNull(workItem.UpdatedAt);
        }

        [Fact]
        public void ChangeStatus_Should_Throw_For_Invalid_Status()
        {
            // Arrange
            var workItem = new WorkItem(
                "Implement testing",
                null,
                WorkItemPriority.Medium);

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                workItem.ChangeStatus((WorkItemStatus)999));
        }

        [Fact]
        public void Update_Should_Change_Title_Description_And_Priority()
        {
            // Arrange
            var workItem = new WorkItem(
                "Original title",
                "Original description",
                WorkItemPriority.Low);

            // Act
            workItem.Update(
                "Updated title",
                "Updated description",
                WorkItemPriority.High);

            // Assert
            Assert.Equal("Updated title", workItem.Title);
            Assert.Equal("Updated description", workItem.Description);
            Assert.Equal(WorkItemPriority.High, workItem.Priority);
            Assert.NotNull(workItem.UpdatedAt);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("   ")]
        [InlineData("\t")]
        public void Constructor_Should_Reject_Invalid_Titles(string invalidTitle)
        {
            // Act
            Action action = () => new WorkItem(
                invalidTitle,
                "Testing title validation",
                WorkItemPriority.Medium);

            // Assert
            Assert.Throws<ArgumentException>(action);
        }

        [Fact]
        public void Constructor_Should_Create_WorkItem_As_Not_Deleted()
        {
            // Arrange & Act
            var workItem = new WorkItem(
                "Test WorkItem",
                "Soft delete testing",
                WorkItemPriority.Medium);

            // Assert
            Assert.False(workItem.IsDeleted);
            Assert.Null(workItem.DeletedAt);
        }

        [Fact]
        public void SoftDelete_Should_Mark_WorkItem_As_Deleted()
        {
            // Arrange
            var workItem = new WorkItem(
                "Test WorkItem",
                "Soft delete testing",
                WorkItemPriority.Medium);

            // Act
            workItem.SoftDelete();

            // Assert
            Assert.True(workItem.IsDeleted);
            Assert.NotNull(workItem.DeletedAt);
        }

        [Fact]
        public void SoftDelete_Should_Set_DeletedAt_And_UpdatedAt()
        {
            // Arrange
            var workItem = new WorkItem(
                "Test WorkItem",
                "Soft delete testing",
                WorkItemPriority.Medium);

            var beforeDeletion = DateTime.UtcNow;

            // Act
            workItem.SoftDelete();

            var afterDeletion = DateTime.UtcNow;

            // Assert
            Assert.NotNull(workItem.DeletedAt);
            Assert.NotNull(workItem.UpdatedAt);

            Assert.InRange(
                workItem.DeletedAt.Value,
                beforeDeletion,
                afterDeletion);

            Assert.Equal(
                workItem.DeletedAt,
                workItem.UpdatedAt);

            Assert.Equal(
                DateTimeKind.Utc,
                workItem.DeletedAt.Value.Kind);
        }

        [Fact]
        public void SoftDelete_Should_Not_Change_Timestamps_When_Already_Deleted()
        {
            // Arrange
            var workItem = new WorkItem(
                "Test WorkItem",
                "Soft delete testing",
                WorkItemPriority.Medium);

            workItem.SoftDelete();

            var originalDeletedAt = workItem.DeletedAt;
            var originalUpdatedAt = workItem.UpdatedAt;

            // Act
            workItem.SoftDelete();

            // Assert
            Assert.True(workItem.IsDeleted);

            Assert.Equal(
                originalDeletedAt,
                workItem.DeletedAt);

            Assert.Equal(
                originalUpdatedAt,
                workItem.UpdatedAt);
        }

        [Fact]
        public void Restore_Should_Set_IsDeleted_To_False()
        {
            // Arrange
            var workItem = new WorkItem(
                "Restore testing",
                "Testing work item restoration",
                WorkItemPriority.Medium);

            workItem.SoftDelete();

            // Act
            workItem.Restore();

            // Assert
            Assert.False(workItem.IsDeleted);
        }

        [Fact]
        public void Restore_Should_Clear_DeletedAt()
        {
            // Arrange
            var workItem = new WorkItem(
                "Restore testing",
                "Testing deletion timestamp",
                WorkItemPriority.Medium);

            workItem.SoftDelete();

            Assert.NotNull(workItem.DeletedAt);

            // Act
            workItem.Restore();

            // Assert
            Assert.Null(workItem.DeletedAt);
        }

        [Fact]
        public void Restore_Should_Update_UpdatedAt()
        {
            // Arrange
            var workItem = new WorkItem(
                "Restore testing",
                "Testing modification timestamp",
                WorkItemPriority.Medium);

            workItem.SoftDelete();

            var beforeRestore = DateTime.UtcNow;

            // Act
            workItem.Restore();

            var afterRestore = DateTime.UtcNow;

            // Assert
            Assert.NotNull(workItem.UpdatedAt);

            Assert.InRange(
                workItem.UpdatedAt!.Value,
                beforeRestore,
                afterRestore);
        }

        [Fact]
        public void Restore_Should_Do_Nothing_When_Already_Active()
        {
            // Arrange
            var workItem = new WorkItem(
                "Active work item",
                "Testing restoration of active work item",
                WorkItemPriority.Medium);

            var originalUpdatedAt = workItem.UpdatedAt;

            // Act
            workItem.Restore();

            // Assert
            Assert.False(workItem.IsDeleted);
            Assert.Null(workItem.DeletedAt);
            Assert.Equal(originalUpdatedAt, workItem.UpdatedAt);
        }
    }
}
