
using FlowOps.Application.Common.Constants;
using FlowOps.Domain.Enums;
using FlowOps.Integration.Tests.Fixtures;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class WorkItemDeletedIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    private const string Endpoint =
        "/api/workitems/deleted";

    public WorkItemDeletedIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetDeleted_Should_Return_Deleted_WorkItems_For_Admin()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var title = $"Deleted-{Guid.NewGuid():N}";

        var id = await CreateWorkItemAsync(client, title);

        await DeleteWorkItemAsync(client, id);

        // Act
        var response = await client.GetAsync(
            $"{Endpoint}?search={title}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var item = Assert.Single(
            result.GetProperty("items").EnumerateArray());

        Assert.Equal(id, item.GetProperty("id").GetGuid());
        Assert.Equal(title, item.GetProperty("title").GetString());

        Assert.NotEqual(
            JsonValueKind.Null,
            item.GetProperty("deletedAt").ValueKind);

        Assert.Equal(
            1,
            result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task GetDeleted_Should_Exclude_Active_WorkItems()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var prefix = $"ActiveFilter-{Guid.NewGuid():N}";

        var activeId = await CreateWorkItemAsync(
            client, $"{prefix}-Active");

        var deletedId = await CreateWorkItemAsync(
            client, $"{prefix}-Deleted");

        await DeleteWorkItemAsync(client, deletedId);

        // Act
        var response = await client.GetAsync(
            $"{Endpoint}?search={prefix}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var items = result.GetProperty("items")
            .EnumerateArray()
            .ToList();

        var item = Assert.Single(items);

        Assert.Equal(
            deletedId,
            item.GetProperty("id").GetGuid());

        Assert.DoesNotContain(
            items,
            x => x.GetProperty("id").GetGuid() == activeId);

        Assert.Equal(
            1,
            result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task GetDeleted_Should_Exclude_Restored_WorkItems()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var prefix = $"RestoreFilter-{Guid.NewGuid():N}";

        var restoredId = await CreateWorkItemAsync(
            client, $"{prefix}-Restored");

        var deletedId = await CreateWorkItemAsync(
            client, $"{prefix}-Deleted");

        await DeleteWorkItemAsync(client, restoredId);
        await DeleteWorkItemAsync(client, deletedId);

        var restoreResponse = await client.PatchAsync(
            $"/api/workitems/{restoredId}/restore",
            null);

        Assert.Equal(
            HttpStatusCode.NoContent,
            restoreResponse.StatusCode);

        // Act
        var response = await client.GetAsync(
            $"{Endpoint}?search={prefix}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var items = result.GetProperty("items")
            .EnumerateArray()
            .ToList();

        var item = Assert.Single(items);

        Assert.Equal(
            deletedId,
            item.GetProperty("id").GetGuid());

        Assert.DoesNotContain(
            items,
            x => x.GetProperty("id").GetGuid() == restoredId);

        Assert.Equal(
            1,
            result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task GetDeleted_Should_Return_Correct_Pagination()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var prefix = $"DeletedPaging-{Guid.NewGuid():N}";

        var createdIds = new List<Guid>();

        for (var i = 1; i <= 3; i++)
        {
            var id = await CreateWorkItemAsync(
                client, $"{prefix}-{i}");

            createdIds.Add(id);

            await DeleteWorkItemAsync(client, id);
        }

        // Act
        var firstResponse = await client.GetAsync(
            $"{Endpoint}?pageNumber=1&pageSize=2&search={prefix}");

        var secondResponse = await client.GetAsync(
            $"{Endpoint}?pageNumber=2&pageSize=2&search={prefix}");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            firstResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.OK,
            secondResponse.StatusCode);

        var firstPage = await firstResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        var secondPage = await secondResponse.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            2,
            firstPage.GetProperty("items").GetArrayLength());

        Assert.Equal(
            1,
            secondPage.GetProperty("items").GetArrayLength());

        Assert.Equal(
            3,
            firstPage.GetProperty("totalCount").GetInt32());

        Assert.Equal(
            3,
            secondPage.GetProperty("totalCount").GetInt32());

        Assert.Equal(
            2,
            firstPage.GetProperty("totalPages").GetInt32());

        Assert.Equal(
            1,
            firstPage.GetProperty("pageNumber").GetInt32());

        Assert.Equal(
            2,
            secondPage.GetProperty("pageNumber").GetInt32());

        Assert.True(
            firstPage.GetProperty("hasNextPage").GetBoolean());

        Assert.False(
            secondPage.GetProperty("hasNextPage").GetBoolean());

        Assert.True(
            secondPage.GetProperty("hasPreviousPage").GetBoolean());

        var returnedIds = firstPage.GetProperty("items")
            .EnumerateArray()
            .Concat(secondPage.GetProperty("items").EnumerateArray())
            .Select(x => x.GetProperty("id").GetGuid())
            .ToList();

        Assert.Equal(3, returnedIds.Distinct().Count());

        Assert.Equal(
            createdIds.OrderBy(x => x).ToArray(),
            returnedIds.OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task GetDeleted_Should_Support_CaseInsensitive_Search()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var prefix = $"SearchDeleted-{Guid.NewGuid():N}";

        var matchingId = await CreateWorkItemAsync(
            client, $"{prefix}-Invoice");

        var otherId = await CreateWorkItemAsync(
            client, $"{prefix}-Report");

        await DeleteWorkItemAsync(client, matchingId);
        await DeleteWorkItemAsync(client, otherId);

        var search = $"{prefix}-INVOICE".ToUpperInvariant();

        // Act
        var response = await client.GetAsync(
            $"{Endpoint}?search={search}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        var item = Assert.Single(
            result.GetProperty("items").EnumerateArray());

        Assert.Equal(
            matchingId,
            item.GetProperty("id").GetGuid());

        Assert.Equal(
            1,
            result.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task GetDeleted_Should_Return_Empty_Result_When_No_Match()
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        var search = $"NoMatch-{Guid.NewGuid():N}";

        // Act
        var response = await client.GetAsync(
            $"{Endpoint}?search={search}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            0,
            result.GetProperty("items").GetArrayLength());

        Assert.Equal(
            0,
            result.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    [InlineData(1, 101)]
    public async Task GetDeleted_Should_Return_BadRequest_For_Invalid_Pagination(
        int pageNumber,
        int pageSize)
    {
        // Arrange
        using var client =
            _factory.CreateAuthenticatedClient(RoleNames.Admin);

        // Act
        var response = await client.GetAsync(
            $"{Endpoint}?pageNumber={pageNumber}&pageSize={pageSize}");

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Member)]
    [InlineData(RoleNames.Manager)]
    public async Task GetDeleted_Should_Return_Forbidden_For_NonAdmin(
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
    public async Task GetDeleted_Should_Return_Unauthorized_Without_Token()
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

    private static async Task<Guid> CreateWorkItemAsync(
        HttpClient client,
        string title)
    {
        var request = new
        {
            Title = title,
            Description = "Deleted work item integration testing",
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

    private static async Task DeleteWorkItemAsync(
        HttpClient client,
        Guid id)
    {
        var response = await client.DeleteAsync(
            $"/api/workitems/{id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }
}
