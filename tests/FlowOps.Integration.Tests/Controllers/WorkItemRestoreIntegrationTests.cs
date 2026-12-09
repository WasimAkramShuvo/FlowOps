using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Infrastructure.Persistence;
using FlowOps.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemRestoreIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemRestoreIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Restore_Should_Restore_SoftDeleted_WorkItem_In_Database()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem = await CreateDeletedWorkItemAsync(client);

        // Act
        var response = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var restoredWorkItem = await dbContext.WorkItems
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == workItem.Id);

        Assert.NotNull(restoredWorkItem);
        Assert.False(restoredWorkItem.IsDeleted);
        Assert.Null(restoredWorkItem.DeletedAt);
        Assert.NotNull(restoredWorkItem.UpdatedAt);

        Assert.Equal(
            workItem.Title,
            restoredWorkItem.Title);
    }

    [Fact]
    public async Task Restore_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItemId = Guid.NewGuid();

        // Act
        var response = await client.PatchAsync(
            $"/api/workitems/{workItemId}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Restore_Should_Return_Conflict_When_WorkItem_Is_Already_Active()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem = await CreateWorkItemAsync(client);

        // Act
        var response = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Conflict,
            response.StatusCode);

        var problem = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            409,
            problem.GetProperty("status").GetInt32());

        Assert.Equal(
            "Work item is already active.",
            problem.GetProperty("title").GetString());

        var histories = await GetHistoryAsync(
            client,
            workItem.Id);

        var history = Assert.Single(histories);

        Assert.Equal(
            WorkItemHistoryAction.Created,
            history.Action);
    }

    [Theory]
    [InlineData(RoleNames.Manager)]
    [InlineData(RoleNames.Member)]
    public async Task Restore_Should_Return_Forbidden_For_NonAdmin(
        string role)
    {
        // Arrange
        using var adminClient =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem =
            await CreateDeletedWorkItemAsync(adminClient);

        using var client =
            _factory.CreateAuthenticatedClient(
                role,
                Guid.NewGuid());

        // Act
        var response = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        var getResponse = await adminClient.GetAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);

        var histories = await GetHistoryAsync(
            adminClient,
            workItem.Id);

        Assert.Equal(2, histories.Count);

        Assert.DoesNotContain(
            histories,
            x => x.Action == WorkItemHistoryAction.Restored);
    }

    [Fact]
    public async Task Restore_Should_Return_Unauthorized_When_Not_Authenticated()
    {
        // Arrange
        using var adminClient =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem =
            await CreateDeletedWorkItemAsync(adminClient);

        using var client = _factory.CreateClient();

        // Act
        var response = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        var getResponse = await adminClient.GetAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);

        var histories = await GetHistoryAsync(
            adminClient,
            workItem.Id);

        Assert.Equal(2, histories.Count);

        Assert.DoesNotContain(
            histories,
            x => x.Action == WorkItemHistoryAction.Restored);
    }

    [Fact]
    public async Task GetById_Should_Return_WorkItem_After_Restoration()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem = await CreateDeletedWorkItemAsync(client);

        var beforeRestoreResponse = await client.GetAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            beforeRestoreResponse.StatusCode);

        var restoreResponse = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            restoreResponse.StatusCode);

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{workItem.Id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var restoredWorkItem = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(restoredWorkItem);

        Assert.Equal(workItem.Id, restoredWorkItem.Id);
        Assert.Equal(workItem.Title, restoredWorkItem.Title);
        Assert.Equal(
            workItem.Description,
            restoredWorkItem.Description);
        Assert.Equal(workItem.Priority, restoredWorkItem.Priority);
        Assert.Equal(workItem.Status, restoredWorkItem.Status);
        Assert.Equal(workItem.CreatedAt, restoredWorkItem.CreatedAt, TimeSpan.FromMicroseconds(1));
    }

    [Fact]
    public async Task GetPaged_Should_Include_Restored_WorkItem()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem = await CreateDeletedWorkItemAsync(client);

        var searchUrl =
            "/api/workitems/paged" +
            "?PageNumber=1&PageSize=10" +
            $"&Search={Uri.EscapeDataString(workItem.Title)}";

        var beforeRestoreResponse =
            await client.GetAsync(searchUrl);

        Assert.Equal(
            HttpStatusCode.OK,
            beforeRestoreResponse.StatusCode);

        var beforeRestoreResult = await beforeRestoreResponse
            .Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            0,
            beforeRestoreResult
                .GetProperty("totalCount")
                .GetInt32());

        var restoreResponse = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            restoreResponse.StatusCode);

        // Act
        var response = await client.GetAsync(searchUrl);

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var items = result.GetProperty("items")
            .EnumerateArray()
            .ToList();

        var restoredItem = Assert.Single(items);

        Assert.Equal(
            workItem.Id,
            restoredItem.GetProperty("id").GetGuid());

        Assert.Equal(
            1,
            result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Restore_Should_Create_Restored_Audit_History()
    {
        // Arrange
        var creatorUserId = Guid.NewGuid();
        var deletedByUserId = Guid.NewGuid();
        var restoredByUserId = Guid.NewGuid();

        using var creatorClient =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                creatorUserId);

        using var deleteClient =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                deletedByUserId);

        using var restoreClient =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                restoredByUserId);

        var workItem =
            await CreateWorkItemAsync(creatorClient);

        var deleteResponse = await deleteClient.DeleteAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            deleteResponse.StatusCode);

        // Act
        var response = await restoreClient.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        var histories = await GetHistoryAsync(
            restoreClient,
            workItem.Id);

        Assert.Equal(3, histories.Count);

        var createdHistory = histories[0];
        var deletedHistory = histories[1];
        var restoredHistory = histories[2];

        // Creation history
        Assert.Equal(
            WorkItemHistoryAction.Created,
            createdHistory.Action);

        Assert.Equal(
            creatorUserId,
            createdHistory.ChangedByUserId);

        // Deletion history
        Assert.Equal(
            WorkItemHistoryAction.Deleted,
            deletedHistory.Action);

        Assert.Equal(
            deletedByUserId,
            deletedHistory.ChangedByUserId);

        // Restoration history
        Assert.Equal(
            WorkItemHistoryAction.Restored,
            restoredHistory.Action);

        Assert.Equal(
            workItem.Id,
            restoredHistory.WorkItemId);

        Assert.Equal(
            restoredByUserId,
            restoredHistory.ChangedByUserId);

        Assert.Null(restoredHistory.OldValue);

        Assert.Equal(
            workItem.Title,
            restoredHistory.NewValue);

        Assert.NotEqual(
            default,
            restoredHistory.CreatedAt);

        // Chronological ordering
        Assert.True(
            createdHistory.CreatedAt <=
            deletedHistory.CreatedAt);

        Assert.True(
            deletedHistory.CreatedAt <=
            restoredHistory.CreatedAt);
    }

    [Fact]
    public async Task Restore_Should_Not_Create_Duplicate_History_When_Already_Restored()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem = await CreateDeletedWorkItemAsync(client);

        var firstResponse = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        var originalHistories = await GetHistoryAsync(
            client,
            workItem.Id);

        Assert.Equal(3, originalHistories.Count);

        // Act
        var secondResponse = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        // Assert
        Assert.Equal(
            HttpStatusCode.Conflict,
            secondResponse.StatusCode);

        var histories = await GetHistoryAsync(
            client,
            workItem.Id);

        Assert.Equal(3, histories.Count);

        Assert.Single(
            histories.Where(
                x => x.Action == WorkItemHistoryAction.Restored));

        Assert.Equal(
            originalHistories.Select(x => x.Id).ToArray(),
            histories.Select(x => x.Id).ToArray());
    }

    private static async Task<WorkItemResponse> CreateWorkItemAsync(
        HttpClient client)
    {
        var request = new CreateWorkItemRequest
        {
            Title = $"Restore-{Guid.NewGuid():N}",
            Description = "Work item for restoration integration testing",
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

    private static async Task<WorkItemResponse> CreateDeletedWorkItemAsync(
        HttpClient client)
    {
        var workItem = await CreateWorkItemAsync(client);

        var response = await client.DeleteAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        return workItem;
    }

    private static async Task<List<WorkItemHistoryResponse>> GetHistoryAsync(
        HttpClient client,
        Guid workItemId)
    {
        var response = await client.GetAsync(
            $"/api/workitems/{workItemId}/history");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var histories = await response.Content
            .ReadFromJsonAsync<List<WorkItemHistoryResponse>>();

        Assert.NotNull(histories);

        return histories;
    }
}