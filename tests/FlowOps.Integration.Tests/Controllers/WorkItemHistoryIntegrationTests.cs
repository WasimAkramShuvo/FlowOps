using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Integration.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemHistoryIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemHistoryIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetHistory_Should_Return_CreationHistory_For_Admin()
    {
        // Arrange
        var creatorUserId = Guid.NewGuid();

        var workItem = await CreateWorkItemAsync(
            creatorUserId);

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                Guid.NewGuid());

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{workItem.Id}/history");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var histories = await response.Content
            .ReadFromJsonAsync<List<WorkItemHistoryResponse>>();

        Assert.NotNull(histories);

        var history = Assert.Single(histories);

        Assert.Equal(
            workItem.Id,
            history.WorkItemId);

        Assert.Equal(
            creatorUserId,
            history.ChangedByUserId);

        Assert.Equal(
            WorkItemHistoryAction.Created,
            history.Action);

        Assert.Null(history.OldValue);

        Assert.Equal(
            workItem.Title,
            history.NewValue);

        Assert.NotEqual(
            default,
            history.CreatedAt);
    }

    [Fact]
    public async Task GetHistory_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var workItemId = Guid.NewGuid();

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                Guid.NewGuid());

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{workItemId}/history");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetHistory_Should_Return_Unauthorized_When_Not_Authenticated()
    {
        // Arrange
        var workItem = await CreateWorkItemAsync(
            Guid.NewGuid());

        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{workItem.Id}/history");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Manager)]
    [InlineData(RoleNames.Member)]
    public async Task GetHistory_Should_Return_Forbidden_For_NonAdmin(
        string role)
    {
        // Arrange
        var workItem = await CreateWorkItemAsync(
            Guid.NewGuid());

        using var client =
            _factory.CreateAuthenticatedClient(
                role,
                Guid.NewGuid());

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{workItem.Id}/history");

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetHistory_Should_Return_Creation_And_Deletion_History_For_SoftDeleted_WorkItem()
    {
        // Arrange
        var creatorUserId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        var workItem = await CreateWorkItemAsync(
            creatorUserId);

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                adminUserId);

        var deleteResponse = await client.DeleteAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            deleteResponse.StatusCode);

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{workItem.Id}/history");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var histories = await response.Content
            .ReadFromJsonAsync<List<WorkItemHistoryResponse>>();

        Assert.NotNull(histories);
        Assert.Equal(2, histories.Count);

        // Creation history
        var createdHistory = histories[0];

        Assert.Equal(
            WorkItemHistoryAction.Created,
            createdHistory.Action);

        Assert.Equal(
            workItem.Id,
            createdHistory.WorkItemId);

        Assert.Equal(
            creatorUserId,
            createdHistory.ChangedByUserId);

        Assert.Null(createdHistory.OldValue);

        Assert.Equal(
            workItem.Title,
            createdHistory.NewValue);

        // Deletion history
        var deletedHistory = histories[1];

        Assert.Equal(
            WorkItemHistoryAction.Deleted,
            deletedHistory.Action);

        Assert.Equal(
            workItem.Id,
            deletedHistory.WorkItemId);

        Assert.Equal(
            adminUserId,
            deletedHistory.ChangedByUserId);

        Assert.Equal(
            workItem.Title,
            deletedHistory.OldValue);

        Assert.Null(deletedHistory.NewValue);

        // Chronological ordering
        Assert.True(
            createdHistory.CreatedAt <=
            deletedHistory.CreatedAt);

        // Deleted WorkItem remains hidden
        var getResponse = await client.GetAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    private async Task<WorkItemResponse> CreateWorkItemAsync(
        Guid userId)
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                userId);

        var request = new CreateWorkItemRequest
        {
            Title = $"History API test {Guid.NewGuid():N}",
            Description = "Testing WorkItem history API",
            Priority = WorkItemPriority.Medium
        };

        var response = await client.PostAsJsonAsync(
            "/api/workitems",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var workItem = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(workItem);

        return workItem;
    }
}