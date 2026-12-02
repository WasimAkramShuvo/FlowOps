
using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.Authentication;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Infrastructure.Persistence;
using FlowOps.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemAssignmentIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemAssignmentIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    public async Task Assign_Should_Return_NoContent_And_Save_Assignment(
        string role)
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        using var client =
            _factory.CreateAuthenticatedClient(role);

        var request = new AssignWorkItemRequest
        {
            UserId = userId
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, userId);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    public async Task Unassign_Should_Return_NoContent_And_Remove_Assignment(
        string role)
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        await AssignWorkItemAsync(workItemId, userId);

        using var client =
            _factory.CreateAuthenticatedClient(role);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{workItemId}/assignment");

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, null);
    }

    [Fact]
    public async Task Assign_Should_Return_NotFound_When_User_Does_Not_Exist()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var request = new AssignWorkItemRequest
        {
            UserId = Guid.NewGuid()
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, null);
    }

    [Fact]
    public async Task Assign_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();
        var userId = await CreateUserAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var request = new AssignWorkItemRequest
        {
            UserId = userId
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{nonExistingId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Unassign_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{nonExistingId}/assignment");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Assign_Should_Return_Forbidden_For_Member()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Member);

        var request = new AssignWorkItemRequest
        {
            UserId = userId
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, null);
    }

    [Fact]
    public async Task Unassign_Should_Return_Forbidden_For_Member()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        await AssignWorkItemAsync(workItemId, userId);

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Member);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{workItemId}/assignment");

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, userId);
    }

    [Fact]
    public async Task Assign_Should_Return_Unauthorized_When_Token_Is_Missing()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        using var client = _factory.CreateClient();

        var request = new AssignWorkItemRequest
        {
            UserId = userId
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, null);
    }

    [Fact]
    public async Task Unassign_Should_Return_Unauthorized_When_Token_Is_Missing()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        await AssignWorkItemAsync(workItemId, userId);

        using var client = _factory.CreateClient();

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{workItemId}/assignment");

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, userId);
    }

    [Fact]
    public async Task Assign_Should_Replace_Existing_Assigned_User()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();

        var firstUserId = await CreateUserAsync();
        var secondUserId = await CreateUserAsync();

        await AssignWorkItemAsync(workItemId, firstUserId);

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var request = new AssignWorkItemRequest
        {
            UserId = secondUserId
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, secondUserId);
    }

    [Fact]
    public async Task Assign_Should_Return_NoContent_When_User_Is_Already_Assigned()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();
        var userId = await CreateUserAsync();

        await AssignWorkItemAsync(workItemId, userId);

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var request = new AssignWorkItemRequest
        {
            UserId = userId
        };

        // Act
        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{workItemId}/assignment",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, userId);
    }

    [Fact]
    public async Task Unassign_Should_Return_NoContent_When_Already_Unassigned()
    {
        // Arrange
        var workItemId = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{workItemId}/assignment");

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        await AssertAssignmentAsync(workItemId, null);
    }

    // Helper methods

    private async Task<Guid> CreateWorkItemAsync()
    {
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var request = new CreateWorkItemRequest
        {
            Title = $"Assignment Test {Guid.NewGuid():N}",
            Description = "Testing work item assignment",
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

    private async Task<Guid> CreateUserAsync()
    {
        using var client = _factory.CreateClient();

        var request = new RegisterRequest
        {
            Email = $"assignment-{Guid.NewGuid():N}@flowops.local",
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

        await AssertAssignmentAsync(workItemId, userId);
    }

    private async Task AssertAssignmentAsync(
        Guid workItemId,
        Guid? expectedUserId)
    {
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var workItem = await dbContext.WorkItems
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == workItemId);

        Assert.NotNull(workItem);

        Assert.Equal(
            expectedUserId,
            workItem.AssignedToUserId);
    }
}
