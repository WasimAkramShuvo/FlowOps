
using FlowOps.Application.Common;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Queries;
using FlowOps.Application.Services;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using Moq;

namespace FlowOps.Application.Tests.Services;

public class WorkItemDeletedServiceTests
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
    public async Task GetDeletedPagedAsync_Should_Return_Mapped_Deleted_WorkItems()
    {
        // Arrange
        var repositoryMock = new Mock<IWorkItemRepository>();

        var parameters = new WorkItemQueryParameters
        {
            PageNumber = 1,
            PageSize = 10
        };

        var workItem = new WorkItem(
            "Deleted work item",
            "Deleted work item description",
            WorkItemPriority.High);

        workItem.SoftDelete();

        var repositoryResult = new PaginatedResult<WorkItem>
        {
            Items = new List<WorkItem> { workItem },
            PageNumber = 1,
            PageSize = 10,
            TotalCount = 1
        };

        repositoryMock
            .Setup(repository => repository.GetDeletedPagedAsync(
                parameters.PageNumber,
                parameters.PageSize,
                parameters.Search,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(repositoryResult);

        var service = CreateService(repositoryMock);

        // Act
        var result = await service.GetDeletedPagedAsync(parameters);

        // Assert
        var item = Assert.Single(result.Items);

        Assert.Equal(workItem.Id, item.Id);
        Assert.Equal(workItem.Title, item.Title);
        Assert.Equal(workItem.Description, item.Description);
        Assert.Equal(workItem.Priority, item.Priority);
        Assert.Equal(workItem.Status, item.Status);
        Assert.Equal(workItem.DeletedAt, item.DeletedAt);

        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.Equal(1, result.TotalCount);
        Assert.Equal(1, result.TotalPages);
    }

    [Fact]
    public async Task GetDeletedPagedAsync_Should_Return_Empty_Result_When_No_Deleted_WorkItems_Exist()
    {
        // Arrange
        var repositoryMock = new Mock<IWorkItemRepository>();

        var parameters = new WorkItemQueryParameters
        {
            PageNumber = 1,
            PageSize = 10
        };

        var repositoryResult = new PaginatedResult<WorkItem>
        {
            Items = new List<WorkItem>(),
            PageNumber = 1,
            PageSize = 10,
            TotalCount = 0
        };

        repositoryMock
            .Setup(repository => repository.GetDeletedPagedAsync(
                parameters.PageNumber,
                parameters.PageSize,
                parameters.Search,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(repositoryResult);

        var service = CreateService(repositoryMock);

        // Act
        var result = await service.GetDeletedPagedAsync(parameters);

        // Assert
        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
        Assert.Equal(1, result.PageNumber);
        Assert.Equal(10, result.PageSize);
        Assert.False(result.HasNextPage);
        Assert.False(result.HasPreviousPage);
    }

    [Fact]
    public async Task GetDeletedPagedAsync_Should_Forward_Query_Parameters_And_CancellationToken()
    {
        // Arrange
        var repositoryMock = new Mock<IWorkItemRepository>();

        using var cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken = cancellationTokenSource.Token;

        var parameters = new WorkItemQueryParameters
        {
            PageNumber = 2,
            PageSize = 5,
            Search = "restore"
        };

        var workItem = new WorkItem(
            "Restore verification",
            "Deleted work item",
            WorkItemPriority.Medium);

        workItem.SoftDelete();

        var repositoryResult = new PaginatedResult<WorkItem>
        {
            Items = new List<WorkItem> { workItem },
            PageNumber = 2,
            PageSize = 5,
            TotalCount = 11
        };

        repositoryMock
            .Setup(repository => repository.GetDeletedPagedAsync(
                2,
                5,
                "restore",
                cancellationToken))
            .ReturnsAsync(repositoryResult);

        var service = CreateService(repositoryMock);

        // Act
        var result = await service.GetDeletedPagedAsync(
            parameters,
            cancellationToken);

        // Assert
        Assert.Single(result.Items);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(5, result.PageSize);
        Assert.Equal(11, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasPreviousPage);
        Assert.True(result.HasNextPage);

        repositoryMock.Verify(
            repository => repository.GetDeletedPagedAsync(
                2,
                5,
                "restore",
                cancellationToken),
            Times.Once);
    }
}
