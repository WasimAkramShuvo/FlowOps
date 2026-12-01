using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Services;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using Moq;

namespace FlowOps.Application.Tests.Services
{
    public class WorkItemServiceTests
    {
        [Fact]
        public async Task GetAllAsync_Should_Return_All_WorkItems()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItems = new List<WorkItem>
            {
                new WorkItem(
                    "Implement authentication",
                    "Add JWT authentication",
                    WorkItemPriority.High),

                new WorkItem(
                    "Implement dashboard",
                    "Create Angular dashboard",
                    WorkItemPriority.Medium)
            };

            repositoryMock
                .Setup(repo => repo.GetAllAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItems);

            var service = new WorkItemService(
                repositoryMock.Object);

            // Act
            var result = await service.GetAllAsync();

            // Assert
            Assert.Equal(2, result.Count);

            Assert.Equal(workItems[0].Id, result[0].Id);
            Assert.Equal(workItems[0].Title, result[0].Title);
            Assert.Equal(workItems[0].Priority, result[0].Priority);

            Assert.Equal(workItems[1].Id, result[1].Id);
            Assert.Equal(workItems[1].Title, result[1].Title);
            Assert.Equal(workItems[1].Priority, result[1].Priority);

            repositoryMock.Verify(
                repo => repo.GetAllAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetAllAsync_Should_Return_Empty_List_When_No_WorkItems_Exist()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            repositoryMock
                .Setup(repo => repo.GetAllAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<WorkItem>());

            var service = new WorkItemService(
                repositoryMock.Object);

            // Act
            var result = await service.GetAllAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);

            repositoryMock.Verify(
                repo => repo.GetAllAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetByIdAsync_Should_Return_WorkItem_When_Found()
        {
            // Arrange
            var workItem = new WorkItem(
                "Implement unit tests",
                "Test application service",
                WorkItemPriority.Medium);

            var repositoryMock = new Mock<IWorkItemRepository>();

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.GetByIdAsync(workItem.Id);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(workItem.Id, result.Id);
            Assert.Equal("Implement unit tests", result.Title);

            repositoryMock.Verify(
                repo => repo.GetByIdAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetByIdAsync_Should_Return_Null_When_NotFound()
        {
            // Arrange
            var workItemId = Guid.NewGuid();

            var repositoryMock = new Mock<IWorkItemRepository>();

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkItem?)null);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.GetByIdAsync(workItemId);

            // Assert
            Assert.Null(result);

            repositoryMock.Verify(
                repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task CreateAsync_Should_Add_And_Save_WorkItem()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            repositoryMock
                .Setup(repo => repo.AddAsync(
                    It.IsAny<WorkItem>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new WorkItemService(repositoryMock.Object);

            var request = new CreateWorkItemRequest
            {
                Title = "Implement CreateAsync unit test",
                Description = "Verify repository interactions",
                Priority = WorkItemPriority.Medium
            };

            // Act
            var result = await service.CreateAsync(request);

            // Assert
            Assert.NotNull(result);
            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal(request.Title, result.Title);
            Assert.Equal(request.Description, result.Description);
            Assert.Equal(request.Priority, result.Priority);

            repositoryMock.Verify(
                repo => repo.AddAsync(
                    It.Is<WorkItem>(item =>
                        item.Title == request.Title &&
                        item.Description == request.Description &&
                        item.Priority == request.Priority),
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_Should_Update_WorkItem_When_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItem = new WorkItem(
                "Original title",
                "Original description",
                WorkItemPriority.Low);

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.UpdateAsync(
                workItem.Id,
                "Updated title",
                "Updated description",
                WorkItemPriority.High);

            // Assert
            Assert.True(result);
            Assert.Equal("Updated title", workItem.Title);
            Assert.Equal("Updated description", workItem.Description);
            Assert.Equal(WorkItemPriority.High, workItem.Priority);
            Assert.NotNull(workItem.UpdatedAt);

            repositoryMock.Verify(
                repo => repo.Update(workItem),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_Should_Return_False_When_Not_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkItem?)null);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.UpdateAsync(
                workItemId,
                "Updated title",
                "Updated description",
                WorkItemPriority.High);

            // Assert
            Assert.False(result);

            repositoryMock.Verify(
                repo => repo.Update(It.IsAny<WorkItem>()),
                Times.Never);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task ChangeStatusAsync_Should_Update_Status_When_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItem = new WorkItem(
                "Implement status testing",
                "Test ChangeStatusAsync method",
                WorkItemPriority.Medium);

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.ChangeStatusAsync(
                workItem.Id,
                WorkItemStatus.InProgress);

            // Assert
            Assert.True(result);
            Assert.Equal(WorkItemStatus.InProgress, workItem.Status);
            Assert.NotNull(workItem.UpdatedAt);

            repositoryMock.Verify(
                repo => repo.Update(workItem),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task ChangeStatusAsync_Should_Return_False_When_Not_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkItem?)null);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.ChangeStatusAsync(
                workItemId,
                WorkItemStatus.InProgress);

            // Assert
            Assert.False(result);

            repositoryMock.Verify(
                repo => repo.Update(It.IsAny<WorkItem>()),
                Times.Never);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_Should_Delete_WorkItem_When_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItem = new WorkItem(
                "Delete testing",
                "Testing DeleteAsync method",
                WorkItemPriority.Medium);

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(workItem);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.DeleteAsync(workItem.Id);

            // Assert
            Assert.True(result);

            repositoryMock.Verify(
                repo => repo.GetByIdAsync(
                    workItem.Id,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.Delete(workItem),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_Should_Return_False_When_Not_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkItem?)null);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var result = await service.DeleteAsync(workItemId);

            // Assert
            Assert.False(result);

            repositoryMock.Verify(
                repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.Delete(It.IsAny<WorkItem>()),
                Times.Never);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task CreateAsync_Should_Save_WorkItem_With_Correct_Properties()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            WorkItem? capturedWorkItem = null;

            repositoryMock
                .Setup(repo => repo.AddAsync(
                    It.IsAny<WorkItem>(),
                    It.IsAny<CancellationToken>()))
                .Callback<WorkItem, CancellationToken>(
                    (item, _) => capturedWorkItem = item)
                .Returns(Task.CompletedTask);

            repositoryMock
                .Setup(repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(1);

            var service = new WorkItemService(repositoryMock.Object);

            // Act
            var request = new CreateWorkItemRequest
            {
                Title = "Implement authentication",
                Description = "Add JWT authentication to FlowOps",
                Priority = WorkItemPriority.High
            };

            await service.CreateAsync(request);

            // Assert
            Assert.NotNull(capturedWorkItem);

            Assert.Equal(
                "Implement authentication",
                capturedWorkItem.Title);

            Assert.Equal(
                "Add JWT authentication to FlowOps",
                capturedWorkItem.Description);

            Assert.Equal(
                WorkItemPriority.High,
                capturedWorkItem.Priority);

            repositoryMock.Verify(
                repo => repo.AddAsync(
                    It.IsAny<WorkItem>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.SaveChangesAsync(
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

    }
}
