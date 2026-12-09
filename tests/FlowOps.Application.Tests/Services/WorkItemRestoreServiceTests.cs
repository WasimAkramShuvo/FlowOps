using FlowOps.Application.Common;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Services;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using Moq;

namespace FlowOps.Application.Tests.Services
{
    public class WorkItemRestoreServiceTests
    {
        private static WorkItemService CreateService(
            Mock<IWorkItemRepository> repositoryMock)
        {
            var userServiceMock = new Mock<IUserService>();

            return new WorkItemService(
                repositoryMock.Object,
                userServiceMock.Object);
        }

        [Fact]
        public async Task RestoreAsync_Should_Restore_Deleted_WorkItem()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var changedByUserId = Guid.NewGuid();

            var workItem = new WorkItem(
                "Restore work item",
                "Test restoration",
                WorkItemPriority.Medium);

            workItem.SoftDelete();

            Assert.True(workItem.IsDeleted);
            Assert.NotNull(workItem.DeletedAt);

            repositoryMock
                .Setup(repo => repo.GetByIdIncludingDeletedAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.RestoreAsync(
                workItem.Id,
                changedByUserId);

            // Assert
            Assert.Equal(
                RestoreWorkItemResult.Success,
                result);

            Assert.False(workItem.IsDeleted);
            Assert.Null(workItem.DeletedAt);
            Assert.NotNull(workItem.UpdatedAt);

            repositoryMock.Verify(
                repo => repo.GetByIdIncludingDeletedAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task RestoreAsync_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();
            var changedByUserId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.GetByIdIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkItem?)null);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.RestoreAsync(
                workItemId,
                changedByUserId);

            // Assert
            Assert.Equal(
                RestoreWorkItemResult.NotFound,
                result);

            repositoryMock.Verify(
                repo => repo.GetByIdIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.AddHistoryAsync(
                    It.IsAny<WorkItemHistory>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task RestoreAsync_Should_Return_AlreadyActive_When_WorkItem_Is_Not_Deleted()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var changedByUserId = Guid.NewGuid();

            var workItem = new WorkItem(
                "Active work item",
                "Already active",
                WorkItemPriority.High);

            repositoryMock
                .Setup(repo => repo.GetByIdIncludingDeletedAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.RestoreAsync(
                workItem.Id,
                changedByUserId);

            // Assert
            Assert.Equal(
                RestoreWorkItemResult.AlreadyActive,
                result);

            Assert.False(workItem.IsDeleted);
            Assert.Null(workItem.DeletedAt);

            repositoryMock.Verify(
                repo => repo.AddHistoryAsync(
                    It.IsAny<WorkItemHistory>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task RestoreAsync_Should_Create_Restored_Audit_History()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var changedByUserId = Guid.NewGuid();

            var workItem = new WorkItem(
                "Restore audit verification",
                "Verify restored audit history",
                WorkItemPriority.Medium);

            workItem.SoftDelete();

            repositoryMock
                .Setup(repo => repo.GetByIdIncludingDeletedAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.RestoreAsync(
                workItem.Id,
                changedByUserId);

            // Assert
            Assert.Equal(
                RestoreWorkItemResult.Success,
                result);

            repositoryMock.Verify(
                repo => repo.AddHistoryAsync(
                    It.Is<WorkItemHistory>(history =>
                        history.WorkItemId == workItem.Id &&
                        history.ChangedByUserId == changedByUserId &&
                        history.Action == WorkItemHistoryAction.Restored &&
                        history.OldValue == null &&
                        history.NewValue == workItem.Title),
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task RestoreAsync_Should_Forward_CancellationToken()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var changedByUserId = Guid.NewGuid();

            var workItem = new WorkItem(
                "Cancellation token verification",
                "Verify token forwarding",
                WorkItemPriority.Low);

            workItem.SoftDelete();

            using var cancellationTokenSource =
                new CancellationTokenSource();

            var cancellationToken =
                cancellationTokenSource.Token;

            repositoryMock
                .Setup(repo => repo.GetByIdIncludingDeletedAsync(
                    workItem.Id,
                    cancellationToken))
                .ReturnsAsync(workItem);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    cancellationToken))
                .ReturnsAsync(1);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.RestoreAsync(
                workItem.Id,
                changedByUserId,
                cancellationToken);

            // Assert
            Assert.Equal(
                RestoreWorkItemResult.Success,
                result);

            repositoryMock.Verify(
                repo => repo.GetByIdIncludingDeletedAsync(
                    workItem.Id,
                    cancellationToken),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.AddHistoryAsync(
                    It.IsAny<WorkItemHistory>(),
                    cancellationToken),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    cancellationToken),
                Times.Once);
        }
    }
}