using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.Authentication;
using FlowOps.Application.DTOs.Dashboard;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using FlowOps.Infrastructure.Persistence;
using FlowOps.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class DashboardIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    private const string Endpoint =
        "/api/dashboard/summary";

    public DashboardIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetSummary_Should_Return_OK_For_Admin()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        // Act
        var response = await client.GetAsync(Endpoint);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DashboardSummaryResponse>();

        Assert.NotNull(result);
    }

    [Theory]
    [InlineData(RoleNames.Member)]
    [InlineData(RoleNames.Manager)]
    public async Task GetSummary_Should_Return_Forbidden_For_NonAdmin(
        string role)
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(role);

        // Act
        var response = await client.GetAsync(Endpoint);

        // Assert
        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task GetSummary_Should_Return_Unauthorized_Without_Token()
    {
        // Arrange
        using var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync(Endpoint);

        // Assert
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetSummary_Should_Return_Zero_Counts_When_Database_Is_Empty()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        // Act
        var result = await GetSummaryAsync(client);

        // Assert
        AssertZeroCounts(result);
    }

    [Fact]
    public async Task GetSummary_Should_Return_Correct_Status_Counts()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        await SeedWorkItemsAsync(
            CreateWorkItem(WorkItemStatus.Todo),
            CreateWorkItem(WorkItemStatus.Todo),
            CreateWorkItem(WorkItemStatus.InProgress),
            CreateWorkItem(WorkItemStatus.Completed),
            CreateWorkItem(WorkItemStatus.Completed),
            CreateWorkItem(WorkItemStatus.Cancelled));

        // Act
        var result = await GetSummaryAsync(client);

        // Assert
        Assert.Equal(6, result.TotalWorkItems);

        Assert.Equal(2, result.TodoCount);
        Assert.Equal(1, result.InProgressCount);
        Assert.Equal(2, result.CompletedCount);
        Assert.Equal(1, result.CancelledCount);

        Assert.Equal(
            result.TotalWorkItems,
            result.TodoCount +
            result.InProgressCount +
            result.CompletedCount +
            result.CancelledCount);
    }

    [Fact]
    public async Task GetSummary_Should_Return_Correct_Priority_Counts()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        await SeedWorkItemsAsync(
            CreateWorkItem(priority: WorkItemPriority.Low),
            CreateWorkItem(priority: WorkItemPriority.Medium),
            CreateWorkItem(priority: WorkItemPriority.Medium),
            CreateWorkItem(priority: WorkItemPriority.High),
            CreateWorkItem(priority: WorkItemPriority.Critical),
            CreateWorkItem(priority: WorkItemPriority.Critical));

        // Act
        var result = await GetSummaryAsync(client);

        // Assert
        Assert.Equal(6, result.TotalWorkItems);

        Assert.Equal(1, result.LowPriorityCount);
        Assert.Equal(2, result.MediumPriorityCount);
        Assert.Equal(1, result.HighPriorityCount);
        Assert.Equal(2, result.CriticalPriorityCount);

        Assert.Equal(
            result.TotalWorkItems,
            result.LowPriorityCount +
            result.MediumPriorityCount +
            result.HighPriorityCount +
            result.CriticalPriorityCount);
    }

    [Fact]
    public async Task GetSummary_Should_Return_Correct_Assignment_Counts()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var firstUserId = await CreateUserAsync();
        var secondUserId = await CreateUserAsync();

        var assignedItem1 = CreateWorkItem();
        var assignedItem2 = CreateWorkItem();

        assignedItem1.AssignTo(firstUserId);
        assignedItem2.AssignTo(secondUserId);

        await SeedWorkItemsAsync(
            assignedItem1,
            assignedItem2,
            CreateWorkItem());

        // Act
        var result = await GetSummaryAsync(client);

        // Assert
        Assert.Equal(3, result.TotalWorkItems);
        Assert.Equal(2, result.AssignedCount);
        Assert.Equal(1, result.UnassignedCount);

        Assert.Equal(
            result.TotalWorkItems,
            result.AssignedCount +
            result.UnassignedCount);
    }

    [Fact]
    public async Task GetSummary_Should_Exclude_SoftDeleted_WorkItems()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var activeItem = CreateWorkItem(
            WorkItemStatus.Todo,
            WorkItemPriority.Medium);

        var deletedItem = CreateWorkItem(
            WorkItemStatus.Completed,
            WorkItemPriority.Critical);

        deletedItem.SoftDelete();

        await SeedWorkItemsAsync(
            activeItem,
            deletedItem);

        // Act
        var result = await GetSummaryAsync(client);

        // Assert
        Assert.Equal(1, result.TotalWorkItems);

        Assert.Equal(1, result.TodoCount);
        Assert.Equal(0, result.CompletedCount);

        Assert.Equal(1, result.MediumPriorityCount);
        Assert.Equal(0, result.CriticalPriorityCount);

        Assert.Equal(1, result.UnassignedCount);
    }

    [Fact]
    public async Task GetSummary_Should_Include_Restored_WorkItems()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var workItem = CreateWorkItem(
            WorkItemStatus.Completed,
            WorkItemPriority.High);

        workItem.SoftDelete();

        await SeedWorkItemsAsync(workItem);

        var beforeRestore = await GetSummaryAsync(client);

        AssertZeroCounts(beforeRestore);

        // Act
        var restoreResponse = await client.PatchAsync(
            $"/api/workitems/{workItem.Id}/restore",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            restoreResponse.StatusCode);

        var afterRestore = await GetSummaryAsync(client);

        // Assert
        Assert.Equal(1, afterRestore.TotalWorkItems);
        Assert.Equal(1, afterRestore.CompletedCount);
        Assert.Equal(1, afterRestore.HighPriorityCount);
        Assert.Equal(1, afterRestore.UnassignedCount);
    }

    [Fact]
    public async Task GetSummary_Should_Return_Zero_Counts_When_All_WorkItems_Are_Deleted()
    {
        // Arrange
        await ResetWorkItemsAsync();

        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var firstItem = CreateWorkItem(
            WorkItemStatus.Todo,
            WorkItemPriority.Low);

        var secondItem = CreateWorkItem(
            WorkItemStatus.Completed,
            WorkItemPriority.Critical);

        firstItem.SoftDelete();
        secondItem.SoftDelete();

        await SeedWorkItemsAsync(
            firstItem,
            secondItem);

        // Act
        var result = await GetSummaryAsync(client);

        // Assert
        AssertZeroCounts(result);
    }

    private static WorkItem CreateWorkItem(
        WorkItemStatus status = WorkItemStatus.Todo,
        WorkItemPriority priority = WorkItemPriority.Medium)
    {
        var workItem = new WorkItem(
            $"Dashboard-{Guid.NewGuid():N}",
            "Dashboard integration testing",
            priority);

        workItem.ChangeStatus(status);

        return workItem;
    }

    private async Task<Guid> CreateUserAsync()
    {
        using var client = _factory.CreateClient();

        var request = new RegisterRequest
        {
            Email = $"dashboard-{Guid.NewGuid():N}@flowops.local",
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

    private async Task SeedWorkItemsAsync(
        params WorkItem[] workItems)
    {
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        await dbContext.WorkItems.AddRangeAsync(workItems);

        await dbContext.SaveChangesAsync();
    }

    private async Task ResetWorkItemsAsync()
    {
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        await dbContext.WorkItemHistories
            .IgnoreQueryFilters()
            .ExecuteDeleteAsync();

        await dbContext.WorkItems
            .IgnoreQueryFilters()
            .ExecuteDeleteAsync();
    }

    private static async Task<DashboardSummaryResponse>
        GetSummaryAsync(HttpClient client)
    {
        var response = await client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<DashboardSummaryResponse>();

        Assert.NotNull(result);

        return result!;
    }

    private static void AssertZeroCounts(
        DashboardSummaryResponse result)
    {
        Assert.Equal(0, result.TotalWorkItems);

        Assert.Equal(0, result.TodoCount);
        Assert.Equal(0, result.InProgressCount);
        Assert.Equal(0, result.CompletedCount);
        Assert.Equal(0, result.CancelledCount);

        Assert.Equal(0, result.LowPriorityCount);
        Assert.Equal(0, result.MediumPriorityCount);
        Assert.Equal(0, result.HighPriorityCount);
        Assert.Equal(0, result.CriticalPriorityCount);

        Assert.Equal(0, result.AssignedCount);
        Assert.Equal(0, result.UnassignedCount);
    }
}