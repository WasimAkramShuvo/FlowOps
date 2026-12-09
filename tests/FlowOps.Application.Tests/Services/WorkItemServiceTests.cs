using FlowOps.Application.Common;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Queries;
using FlowOps.Application.Services;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using Moq;

namespace FlowOps.Application.Tests.Services
{
    public class WorkItemServiceTests
    {
        private static WorkItemService CreateService(Mock<IWorkItemRepository> repositoryMock)
        {
            var userServiceMock = new Mock<IUserService>();

            return new WorkItemService(
                repositoryMock.Object,
                userServiceMock.Object);
        }

        [Fact]
        public async Task GetPagedAsync_Should_Return_Paginated_WorkItems()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var parameters = new WorkItemQueryParameters
            {
                PageNumber = 2,
                PageSize = 2
            };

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

            var paginatedResult = new PaginatedResult<WorkItem>
            {
                Items = workItems,
                PageNumber = 2,
                PageSize = 2,
                TotalCount = 5
            };

            repositoryMock
                .Setup(repo => repo.GetPagedAsync(
                    parameters,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(paginatedResult);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.GetPagedAsync(parameters);

            // Assert
            Assert.Equal(2, result.Items.Count);

            Assert.Equal(workItems[0].Id, result.Items[0].Id);
            Assert.Equal(workItems[0].Title, result.Items[0].Title);
            Assert.Equal(workItems[0].Priority, result.Items[0].Priority);

            Assert.Equal(workItems[1].Id, result.Items[1].Id);
            Assert.Equal(workItems[1].Title, result.Items[1].Title);
            Assert.Equal(workItems[1].Priority, result.Items[1].Priority);

            Assert.Equal(2, result.PageNumber);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(5, result.TotalCount);
            Assert.Equal(3, result.TotalPages);

            Assert.True(result.HasPreviousPage);
            Assert.True(result.HasNextPage);

            repositoryMock.Verify(
                repo => repo.GetPagedAsync(
                    parameters,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetPagedAsync_Should_Return_Empty_Result_When_No_WorkItems_Exist()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var parameters = new WorkItemQueryParameters
            {
                PageNumber = 1,
                PageSize = 10
            };

            var paginatedResult = new PaginatedResult<WorkItem>
            {
                Items = new List<WorkItem>(),
                PageNumber = 1,
                PageSize = 10,
                TotalCount = 0
            };

            repositoryMock
                .Setup(repo => repo.GetPagedAsync(
                    parameters,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(paginatedResult);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.GetPagedAsync(parameters);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result.Items);

            Assert.Equal(1, result.PageNumber);
            Assert.Equal(10, result.PageSize);
            Assert.Equal(0, result.TotalCount);
            Assert.Equal(0, result.TotalPages);

            Assert.False(result.HasPreviousPage);
            Assert.False(result.HasNextPage);

            repositoryMock.Verify(
                repo => repo.GetPagedAsync(
                    parameters,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetPagedAsync_Should_Forward_QueryParameters_And_CancellationToken()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var parameters = new WorkItemQueryParameters
            {
                PageNumber = 1,
                PageSize = 5,
                Priority = WorkItemPriority.High,
                SortBy = "CreatedAt",
                SortDescending = false
            };

            using var cancellationTokenSource =
                new CancellationTokenSource();

            var cancellationToken = cancellationTokenSource.Token;

            repositoryMock
                .Setup(repo => repo.GetPagedAsync(
                    parameters,
                    cancellationToken))
                .ReturnsAsync(new PaginatedResult<WorkItem>
                {
                    Items = new List<WorkItem>(),
                    PageNumber = 1,
                    PageSize = 5,
                    TotalCount = 0
                });

            var service = CreateService(repositoryMock);

            // Act
            await service.GetPagedAsync(
                parameters,
                cancellationToken);

            // Assert
            repositoryMock.Verify(
                repo => repo.GetPagedAsync(
                    parameters,
                    cancellationToken),
                Times.Once);
        }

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

            var request = new CreateWorkItemRequest
            {
                Title = "Implement CreateAsync unit test",
                Description = "Verify repository interactions",
                Priority = WorkItemPriority.Medium
            };

            // Act
            var changedByUserId = Guid.NewGuid();

            var result = await service.CreateAsync(
                request,
                changedByUserId);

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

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

            var service = CreateService(repositoryMock);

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

            var changedByUserId = Guid.NewGuid();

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

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.DeleteAsync(
                workItem.Id,
                changedByUserId);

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
                repo => repo.AddHistoryAsync(
                    It.Is<WorkItemHistory>(history =>
                        history.WorkItemId == workItem.Id &&
                        history.ChangedByUserId == changedByUserId &&
                        history.Action == WorkItemHistoryAction.Deleted &&
                        history.OldValue == workItem.Title &&
                        history.NewValue == null),
                    It.IsAny<CancellationToken>()),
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
            var changedByUserId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.GetByIdAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync((WorkItem?)null);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.DeleteAsync(
                workItemId,
                changedByUserId);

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
        public async Task DeleteAsync_Should_Throw_When_ChangedByUserId_Is_Empty()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();
            var changedByUserId = Guid.Empty;

            var service = CreateService(repositoryMock);

            // Act
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => service.DeleteAsync(
                    workItemId,
                    changedByUserId));

            // Assert
            Assert.Equal(
                "changedByUserId",
                exception.ParamName);

            repositoryMock.Verify(
                repo => repo.GetByIdAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);

            repositoryMock.Verify(
                repo => repo.Delete(
                    It.IsAny<WorkItem>()),
                Times.Never);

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

            var service = CreateService(repositoryMock);

            // Act
            var request = new CreateWorkItemRequest
            {
                Title = "Implement authentication",
                Description = "Add JWT authentication to FlowOps",
                Priority = WorkItemPriority.High
            };

            var changedByUserId = Guid.NewGuid();

            var result = await service.CreateAsync(
                request,
                changedByUserId);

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

        [Fact]
        public async Task GetHistoryAsync_Should_Return_History_When_WorkItem_Exists()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();
            var changedByUserId = Guid.NewGuid();

            var history = new WorkItemHistory(
                workItemId,
                changedByUserId,
                WorkItemHistoryAction.Created,
                null,
                "Test WorkItem");

            repositoryMock
                .Setup(repo => repo.ExistsIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(repo => repo.GetHistoryAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<WorkItemHistory>
                {
            history
                });

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.GetHistoryAsync(workItemId);

            // Assert
            Assert.NotNull(result);

            var item = Assert.Single(result);

            Assert.Equal(history.Id, item.Id);
            Assert.Equal(workItemId, item.WorkItemId);
            Assert.Equal(changedByUserId, item.ChangedByUserId);
            Assert.Equal(WorkItemHistoryAction.Created, item.Action);
            Assert.Null(item.OldValue);
            Assert.Equal("Test WorkItem", item.NewValue);
            Assert.Equal(history.CreatedAt, item.CreatedAt);

            repositoryMock.Verify(
                repo => repo.ExistsIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.GetHistoryAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetHistoryAsync_Should_Return_Empty_List_When_No_History_Exists()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.ExistsIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(repo => repo.GetHistoryAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<WorkItemHistory>());

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.GetHistoryAsync(workItemId);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);

            repositoryMock.Verify(
                repo => repo.GetHistoryAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);
        }

        [Fact]
        public async Task GetHistoryAsync_Should_Return_Null_When_WorkItem_Not_Found()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();

            repositoryMock
                .Setup(repo => repo.ExistsIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(false);

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.GetHistoryAsync(workItemId);

            // Assert
            Assert.Null(result);

            repositoryMock.Verify(
                repo => repo.ExistsIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()),
                Times.Once);

            repositoryMock.Verify(
                repo => repo.GetHistoryAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task GetHistoryAsync_Should_Return_Creation_And_Deletion_History()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();
            var changedByUserId = Guid.NewGuid();

            var createdHistory = new WorkItemHistory(
                workItemId,
                changedByUserId,
                WorkItemHistoryAction.Created,
                null,
                "Deleted WorkItem");

            var deletedHistory = new WorkItemHistory(
                workItemId,
                changedByUserId,
                WorkItemHistoryAction.Deleted,
                "Deleted WorkItem",
                null);

            repositoryMock
                .Setup(repo => repo.ExistsIncludingDeletedAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(true);

            repositoryMock
                .Setup(repo => repo.GetHistoryAsync(
                    workItemId,
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new List<WorkItemHistory>
                {
            createdHistory,
            deletedHistory
                });

            var service = CreateService(repositoryMock);

            // Act
            var result = await service.GetHistoryAsync(workItemId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count);

            Assert.Collection(
                result,
                item =>
                {
                    Assert.Equal(
                        WorkItemHistoryAction.Created,
                        item.Action);

                    Assert.Null(item.OldValue);
                    Assert.Equal("Deleted WorkItem", item.NewValue);
                },
                item =>
                {
                    Assert.Equal(
                        WorkItemHistoryAction.Deleted,
                        item.Action);

                    Assert.Equal("Deleted WorkItem", item.OldValue);
                    Assert.Null(item.NewValue);
                });
        }

        [Fact]
        public async Task RestoreAsync_Should_Throw_When_ChangedByUserId_Is_Empty()
        {
            // Arrange
            var repositoryMock = new Mock<IWorkItemRepository>();

            var workItemId = Guid.NewGuid();
            var changedByUserId = Guid.Empty;

            var service = CreateService(repositoryMock);

            // Act
            var exception = await Assert.ThrowsAsync<ArgumentException>(
                () => service.RestoreAsync(
                    workItemId,
                    changedByUserId));

            // Assert
            Assert.Equal("changedByUserId", exception.ParamName);

            repositoryMock.VerifyNoOtherCalls();
        }
    }
}
