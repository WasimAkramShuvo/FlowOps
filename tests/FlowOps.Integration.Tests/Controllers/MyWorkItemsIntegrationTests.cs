
using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.Authentication;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Integration.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class MyWorkItemsIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public MyWorkItemsIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetMyWorkItems_Should_Return_Only_Own_Assigned_WorkItems()
    {
        // Arrange
        var memberId = await CreateUserAsync();
        var otherMemberId = await CreateUserAsync();

        var ownWorkItemId = await CreateWorkItemAsync();
        var otherWorkItemId = await CreateWorkItemAsync();
        var unassignedWorkItemId = await CreateWorkItemAsync();

        await AssignWorkItemAsync(ownWorkItemId, memberId);
        await AssignWorkItemAsync(otherWorkItemId, otherMemberId);

        using var client = _factory.CreateAuthenticatedClient(
            RoleNames.Member, memberId);

        // Act
        var result = await GetMyWorkItemsAsync(client);

        // Assert
        var items = GetItems(result);

        var item = Assert.Single(items);

        Assert.Equal(
            ownWorkItemId,
            item.GetProperty("id").GetGuid());

        Assert.Equal(
            memberId,
            item.GetProperty("assignedToUserId").GetGuid());

        Assert.DoesNotContain(items, x =>
            x.GetProperty("id").GetGuid() == otherWorkItemId);

        Assert.DoesNotContain(items, x =>
            x.GetProperty("id").GetGuid() == unassignedWorkItemId);

        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task GetMyWorkItems_Should_Return_Empty_When_User_Has_No_Assignments()
    {
        // Arrange
        var memberId = await CreateUserAsync();
        var otherMemberId = await CreateUserAsync();

        var workItemId = await CreateWorkItemAsync();

        await AssignWorkItemAsync(workItemId, otherMemberId);

        using var client = _factory.CreateAuthenticatedClient(
            RoleNames.Member, memberId);

        // Act
        var result = await GetMyWorkItemsAsync(client);

        // Assert
        Assert.Empty(GetItems(result));
        Assert.Equal(0, result.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, result.GetProperty("totalPages").GetInt32());
    }

    [Fact]
    public async Task GetMyWorkItems_Should_Not_Allow_Overriding_Authenticated_User()
    {
        // Arrange
        var memberId = await CreateUserAsync();
        var otherMemberId = await CreateUserAsync();

        var ownWorkItemId = await CreateWorkItemAsync();
        var otherWorkItemId = await CreateWorkItemAsync();

        await AssignWorkItemAsync(ownWorkItemId, memberId);
        await AssignWorkItemAsync(otherWorkItemId, otherMemberId);

        using var client = _factory.CreateAuthenticatedClient(
            RoleNames.Member, memberId);

        // Act
        var result = await GetMyWorkItemsAsync(
            client,
            $"?assignedToUserId={otherMemberId}");

        // Assert
        var items = GetItems(result);
        var item = Assert.Single(items);

        Assert.Equal(
            ownWorkItemId,
            item.GetProperty("id").GetGuid());

        Assert.Equal(
            memberId,
            item.GetProperty("assignedToUserId").GetGuid());

        Assert.DoesNotContain(items, x =>
            x.GetProperty("id").GetGuid() == otherWorkItemId);
    }

    [Fact]
    public async Task GetMyWorkItems_Should_Return_Unauthorized_When_Token_Is_Missing()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(
            "/api/workitems/me");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetMyWorkItems_Should_Return_Correct_Pagination()
    {
        // Arrange
        var memberId = await CreateUserAsync();
        var otherMemberId = await CreateUserAsync();

        var expectedIds = new List<Guid>();

        for (var i = 0; i < 3; i++)
        {
            var workItemId = await CreateWorkItemAsync();

            await AssignWorkItemAsync(workItemId, memberId);

            expectedIds.Add(workItemId);
        }

        var otherWorkItemId = await CreateWorkItemAsync();

        await AssignWorkItemAsync(otherWorkItemId, otherMemberId);

        using var client = _factory.CreateAuthenticatedClient(
            RoleNames.Member, memberId);

        // Act
        var firstPage = await GetMyWorkItemsAsync(
            client, "?pageNumber=1&pageSize=2");

        var secondPage = await GetMyWorkItemsAsync(
            client, "?pageNumber=2&pageSize=2");

        // Assert
        var firstPageItems = GetItems(firstPage);
        var secondPageItems = GetItems(secondPage);

        Assert.Equal(2, firstPageItems.Length);
        Assert.Single(secondPageItems);

        Assert.Equal(3, firstPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, secondPage.GetProperty("totalCount").GetInt32());

        Assert.Equal(2, firstPage.GetProperty("totalPages").GetInt32());
        Assert.Equal(2, secondPage.GetProperty("totalPages").GetInt32());

        Assert.Equal(1, firstPage.GetProperty("pageNumber").GetInt32());
        Assert.Equal(2, secondPage.GetProperty("pageNumber").GetInt32());

        Assert.Equal(2, firstPage.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, secondPage.GetProperty("pageSize").GetInt32());

        Assert.False(firstPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.True(firstPage.GetProperty("hasNextPage").GetBoolean());

        Assert.True(secondPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(secondPage.GetProperty("hasNextPage").GetBoolean());

        var allItems = firstPageItems
            .Concat(secondPageItems)
            .ToArray();

        Assert.All(allItems, item =>
            Assert.Equal(
                memberId,
                item.GetProperty("assignedToUserId").GetGuid()));

        var actualIds = allItems
            .Select(item => item.GetProperty("id").GetGuid())
            .ToArray();

        Assert.Equal(
            expectedIds.OrderBy(id => id).ToArray(),
            actualIds.OrderBy(id => id).ToArray());
    }

    // Helper methods

    private async Task<JsonElement> GetMyWorkItemsAsync(
        HttpClient client,
        string query = "")
    {
        var response = await client.GetAsync(
            $"/api/workitems/me{query}");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        return await response.Content
            .ReadFromJsonAsync<JsonElement>();
    }

    private static JsonElement[] GetItems(JsonElement result)
    {
        return result.GetProperty("items")
            .EnumerateArray()
            .ToArray();
    }

    private async Task<Guid> CreateUserAsync()
    {
        using var client = _factory.CreateClient();

        var request = new RegisterRequest
        {
            Email = $"my-workitems-{Guid.NewGuid():N}@flowops.local",
            Password = "FlowOpsTest123!",
            ConfirmPassword = "FlowOpsTest123!"
        };

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<AuthResponse>();

        Assert.NotNull(result);
        Assert.NotEqual(Guid.Empty, result.UserId);

        return result.UserId;
    }

    private async Task<Guid> CreateWorkItemAsync()
    {
        using var client = _factory.CreateAuthenticatedClient(
            RoleNames.Admin);

        var request = new CreateWorkItemRequest
        {
            Title = $"My WorkItems Test {Guid.NewGuid():N}",
            Description = "Testing personal work item queries",
            Priority = WorkItemPriority.Medium
        };

        var response = await client.PostAsJsonAsync(
            "/api/workitems",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(result);

        return result.Id;
    }

    private async Task AssignWorkItemAsync(
        Guid workItemId,
        Guid userId)
    {
        using var client = _factory.CreateAuthenticatedClient(
            RoleNames.Admin);

        var request = new AssignWorkItemRequest
        {
            UserId = userId
        };

        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }
}
