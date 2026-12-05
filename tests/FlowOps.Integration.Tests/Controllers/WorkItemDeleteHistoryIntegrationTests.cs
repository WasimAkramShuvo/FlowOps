using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Infrastructure.Persistence;
using FlowOps.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemDeleteHistoryIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemDeleteHistoryIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Delete_Should_SoftDelete_And_Save_AuditHistory()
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

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{workItem.Id}");

        // Assert - HTTP response
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var deletedWorkItem = await dbContext.WorkItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .SingleAsync(
                item => item.Id == workItem.Id);

        Assert.True(deletedWorkItem.IsDeleted);
        Assert.NotNull(deletedWorkItem.DeletedAt);

        Assert.Equal(
            deletedWorkItem.DeletedAt,
            deletedWorkItem.UpdatedAt);

        // Assert - Audit history
        var histories = await dbContext.WorkItemHistories
            .AsNoTracking()
            .Where(history =>
                history.WorkItemId == workItem.Id)
            .ToListAsync();

        Assert.Equal(2, histories.Count);

        var createdHistory = Assert.Single(
            histories.Where(history =>
                history.Action ==
                WorkItemHistoryAction.Created));

        Assert.Equal(
            creatorUserId,
            createdHistory.ChangedByUserId);

        var deletedHistory = Assert.Single(
            histories.Where(history =>
                history.Action ==
                WorkItemHistoryAction.Deleted));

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

        Assert.True(
            deletedHistory.CreatedAt >=
            deletedWorkItem.DeletedAt!.Value);

        // Assert - Deleted item is hidden from API
        var getResponse = await client.GetAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_Should_Not_Create_History_When_Not_Found()
    {
        // Arrange
        var workItemId = Guid.NewGuid();
        var adminUserId = Guid.NewGuid();

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                adminUserId);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{workItemId}");

        // Assert - HTTP response
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        // Assert - No audit history
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var historyExists =
            await dbContext.WorkItemHistories
                .AnyAsync(history =>
                    history.WorkItemId == workItemId);

        Assert.False(historyExists);
    }

    [Fact]
    public async Task Delete_Should_Not_Create_Duplicate_History()
    {
        // Arrange
        var adminUserId = Guid.NewGuid();

        var workItem = await CreateWorkItemAsync(
            adminUserId);

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin,
                adminUserId);

        // Act - First deletion
        var firstResponse = await client.DeleteAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        // Act - Second deletion
        var secondResponse = await client.DeleteAsync(
            $"/api/workitems/{workItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            secondResponse.StatusCode);

        // Assert - Only one deletion history
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var histories = await dbContext.WorkItemHistories
            .AsNoTracking()
            .Where(history =>
                history.WorkItemId == workItem.Id &&
                history.Action ==
                WorkItemHistoryAction.Deleted)
            .ToListAsync();

        Assert.Single(histories);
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
            Title = $"Delete history test {Guid.NewGuid():N}",
            Description = "Testing soft delete audit history",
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