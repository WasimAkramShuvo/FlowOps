using FlowOps.Application.Common.Constants;
using FlowOps.Domain.Enums;
using FlowOps.Infrastructure.Persistence;
using FlowOps.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemSoftDeleteIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemSoftDeleteIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Delete_Should_SoftDelete_WorkItem_In_Database()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var id = await CreateWorkItemAsync(client);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var workItem = await dbContext.WorkItems
            .IgnoreQueryFilters()
            .SingleOrDefaultAsync(x => x.Id == id);

        Assert.NotNull(workItem);
        Assert.True(workItem.IsDeleted);
        Assert.NotNull(workItem.DeletedAt);
        Assert.Equal(
            workItem.DeletedAt,
            workItem.UpdatedAt);
    }

    [Fact]
    public async Task GetById_Should_Return_NotFound_When_SoftDeleted()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var id = await CreateWorkItemAsync(client);

        var deleteResponse = await client.DeleteAsync(
            $"/api/workitems/{id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            deleteResponse.StatusCode);

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/{id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetPaged_Should_Exclude_SoftDeleted_WorkItems()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var title = $"SoftDelete-{Guid.NewGuid():N}";

        var activeId = await CreateWorkItemAsync(
            client,
            title);

        var deletedId = await CreateWorkItemAsync(
            client,
            title);

        var deleteResponse = await client.DeleteAsync(
            $"/api/workitems/{deletedId}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            deleteResponse.StatusCode);

        // Act
        var response = await client.GetAsync(
            $"/api/workitems/paged" +
            $"?PageNumber=1&PageSize=10&Search={title}");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var items = result.GetProperty("items")
            .EnumerateArray()
            .ToList();

        Assert.Single(items);

        Assert.Contains(
            items,
            x => x.GetProperty("id").GetGuid() == activeId);

        Assert.DoesNotContain(
            items,
            x => x.GetProperty("id").GetGuid() == deletedId);

        Assert.Equal(
            1,
            result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Delete_Should_Return_NotFound_When_Already_SoftDeleted()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var id = await CreateWorkItemAsync(client);

        var firstResponse = await client.DeleteAsync(
            $"/api/workitems/{id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            firstResponse.StatusCode);

        // Act
        var secondResponse = await client.DeleteAsync(
            $"/api/workitems/{id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            secondResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_Should_Preserve_Existing_WorkItem_History()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var id = await CreateWorkItemAsync(client);

        List<Guid> originalHistoryIds;

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider
                .GetRequiredService<FlowOpsDbContext>();

            originalHistoryIds = await dbContext.WorkItemHistories
                .Where(x => x.WorkItemId == id)
                .Select(x => x.Id)
                .ToListAsync();
        }

        Assert.NotEmpty(originalHistoryIds);

        // Act
        var response = await client.DeleteAsync(
            $"/api/workitems/{id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        using var verificationScope =
            _factory.Services.CreateScope();

        var verificationContext = verificationScope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var remainingHistoryIds =
            await verificationContext.WorkItemHistories
                .IgnoreQueryFilters()
                .Where(x => x.WorkItemId == id)
                .Select(x => x.Id)
                .ToListAsync();

        Assert.All(
            originalHistoryIds,
            historyId => Assert.Contains(
                historyId,
                remainingHistoryIds));
    }

    private static async Task<Guid> CreateWorkItemAsync(
        HttpClient client,
        string? title = null)
    {
        var request = new
        {
            Title = title ?? $"SoftDelete-{Guid.NewGuid():N}",
            Description = "Work item for soft delete integration testing",
            Priority = WorkItemPriority.Medium
        };

        var response = await client.PostAsJsonAsync(
            "/api/workitems",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var workItem = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        return workItem.GetProperty("id").GetGuid();
    }
}