using FlowOps.Application.Common;
using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.Authentication;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Integration.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemAssignmentFilteringIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemAssignmentFilteringIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetPaged_Should_Return_Only_Assigned_WorkItems()
    {
        // Arrange
        var data = await CreateTestDataAsync();

        // Act
        var result = await GetPagedAsync(
            data.Keyword,
            "isAssigned=true");

        // Assert
        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count());

        Assert.All(result.Items, item =>
            Assert.NotNull(item.AssignedToUserId));

        Assert.Contains(result.Items, item =>
            item.Id == data.FirstWorkItemId);

        Assert.Contains(result.Items, item =>
            item.Id == data.SecondWorkItemId);

        Assert.DoesNotContain(result.Items, item =>
            item.Id == data.UnassignedWorkItemId);
    }

    [Fact]
    public async Task GetPaged_Should_Return_Only_Unassigned_WorkItems()
    {
        // Arrange
        var data = await CreateTestDataAsync();

        // Act
        var result = await GetPagedAsync(
            data.Keyword,
            "isAssigned=false");

        // Assert
        Assert.Equal(1, result.TotalCount);

        var workItem = Assert.Single(result.Items);

        Assert.Equal(
            data.UnassignedWorkItemId,
            workItem.Id);

        Assert.Null(workItem.AssignedToUserId);
    }

    [Fact]
    public async Task GetPaged_Should_Filter_WorkItems_By_Assigned_User()
    {
        // Arrange
        var data = await CreateTestDataAsync();

        // Act
        var result = await GetPagedAsync(
            data.Keyword,
            $"assignedToUserId={data.FirstUserId}");

        // Assert
        Assert.Equal(1, result.TotalCount);

        var workItem = Assert.Single(result.Items);

        Assert.Equal(
            data.FirstWorkItemId,
            workItem.Id);

        Assert.Equal(
            data.FirstUserId,
            workItem.AssignedToUserId);
    }

    [Fact]
    public async Task GetPaged_Should_Combine_Assigned_User_And_Assigned_Status()
    {
        // Arrange
        var data = await CreateTestDataAsync();

        // Act
        var result = await GetPagedAsync(
            data.Keyword,
            $"assignedToUserId={data.FirstUserId}" +
            "&isAssigned=true");

        // Assert
        Assert.Equal(1, result.TotalCount);

        var workItem = Assert.Single(result.Items);

        Assert.Equal(
            data.FirstWorkItemId,
            workItem.Id);

        Assert.Equal(
            data.FirstUserId,
            workItem.AssignedToUserId);
    }

    [Fact]
    public async Task GetPaged_Should_Return_Empty_When_Assignment_Filters_Conflict()
    {
        // Arrange
        var data = await CreateTestDataAsync();

        // Act
        var result = await GetPagedAsync(
            data.Keyword,
            $"assignedToUserId={data.FirstUserId}" +
            "&isAssigned=false");

        // Assert
        Assert.Empty(result.Items);

        Assert.Equal(0, result.TotalCount);

        Assert.Equal(0, result.TotalPages);

        Assert.False(result.HasNextPage);

        Assert.False(result.HasPreviousPage);
    }

    // Helper methods
    private async Task<AssignmentTestData> CreateTestDataAsync()
    {
        var keyword = $"AssignmentFilter{Guid.NewGuid():N}";

        var firstUserId = await CreateUserAsync();
        var secondUserId = await CreateUserAsync();

        var firstWorkItemId = await CreateWorkItemAsync(
            $"{keyword} First");

        var secondWorkItemId = await CreateWorkItemAsync(
            $"{keyword} Second");

        var unassignedWorkItemId = await CreateWorkItemAsync(
            $"{keyword} Unassigned");

        await AssignWorkItemAsync(
            firstWorkItemId,
            firstUserId);

        await AssignWorkItemAsync(
            secondWorkItemId,
            secondUserId);

        return new AssignmentTestData(
            keyword,
            firstUserId,
            secondUserId,
            firstWorkItemId,
            secondWorkItemId,
            unassignedWorkItemId);
    }

    private async Task<Guid> CreateUserAsync()
    {
        using var client = _factory.CreateClient();

        var request = new RegisterRequest
        {
            Email = $"assignment-filter-{Guid.NewGuid():N}@flowops.local",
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

    private async Task<Guid> CreateWorkItemAsync(
        string title)
    {
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var request = new CreateWorkItemRequest
        {
            Title = title,
            Description = "Testing assignment filtering",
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
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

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

    private async Task<PaginatedResult<WorkItemResponse>>
        GetPagedAsync(
            string keyword,
            string filters)
    {
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var url =
            $"/api/workitems/paged?search={keyword}" +
            $"&pageNumber=1&pageSize=10&{filters}";

        var response = await client.GetAsync(url);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        return result;
    }

    private sealed record AssignmentTestData(
        string Keyword,
        Guid FirstUserId,
        Guid SecondUserId,
        Guid FirstWorkItemId,
        Guid SecondWorkItemId,
        Guid UnassignedWorkItemId);
}