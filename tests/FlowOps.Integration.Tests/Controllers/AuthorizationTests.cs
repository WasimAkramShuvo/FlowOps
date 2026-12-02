using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Domain.Enums;
using FlowOps.Integration.Tests.Fixtures;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace FlowOps.Integration.Tests.Controllers;

public class AuthorizationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthorizationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_Should_Return_Unauthorized_When_Token_Is_Missing()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(
            "/api/workitems");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Should_Return_Unauthorized_When_Token_Is_Invalid()
    {
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                "invalid-token");

        var response = await client.GetAsync(
            "/api/workitems");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    [InlineData(RoleNames.Member)]
    public async Task GetAll_Should_Return_Ok_For_Allowed_Roles(
        string role)
    {
        using var client =
            _factory.CreateAuthenticatedClient(role);

        var response = await client.GetAsync(
            "/api/workitems");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    public async Task Create_Should_Return_Created_For_Allowed_Roles(
        string role)
    {
        using var client =
            _factory.CreateAuthenticatedClient(role);

        var response = await client.PostAsJsonAsync(
            "/api/workitems",
            CreateRequest());

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_Should_Return_Forbidden_For_Member()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Member);

        var response = await client.PostAsJsonAsync(
            "/api/workitems",
            CreateRequest());

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    public async Task Update_Should_Return_NoContent_For_Allowed_Roles(
        string role)
    {
        var id = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(role);

        var request = new UpdateWorkItemRequest
        {
            Title = "Updated authorization test",
            Description = "Testing update permissions",
            Priority = WorkItemPriority.High
        };

        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{id}",
            request);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_Should_Return_Forbidden_For_Member()
    {
        var id = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Member);

        var request = new UpdateWorkItemRequest
        {
            Title = "Unauthorized update",
            Description = "Testing member restrictions",
            Priority = WorkItemPriority.High
        };

        var response = await client.PutAsJsonAsync(
            $"/api/workitems/{id}",
            request);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Admin)]
    [InlineData(RoleNames.Manager)]
    [InlineData(RoleNames.Member)]
    public async Task ChangeStatus_Should_Return_NoContent_For_Allowed_Roles(
        string role)
    {
        var id = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(role);

        var request = new ChangeWorkItemStatusRequest
        {
            Status = WorkItemStatus.InProgress
        };

        var response = await client.PatchAsJsonAsync(
            $"/api/workitems/{id}/status",
            request);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }

    [Theory]
    [InlineData(RoleNames.Manager)]
    [InlineData(RoleNames.Member)]
    public async Task Delete_Should_Return_Forbidden_For_Restricted_Roles(
        string role)
    {
        var id = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(role);

        var response = await client.DeleteAsync(
            $"/api/workitems/{id}");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task Delete_Should_Return_NoContent_For_Admin()
    {
        var id = await CreateWorkItemAsync();

        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin);

        var response = await client.DeleteAsync(
            $"/api/workitems/{id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);
    }

    [Fact]
    public async Task GetAll_Should_Return_Forbidden_For_Unknown_Role()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                "UnknownRole");

        var response = await client.GetAsync(
            "/api/workitems");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    private static CreateWorkItemRequest CreateRequest()
    {
        return new CreateWorkItemRequest
        {
            Title = "Authorization test work item",
            Description = "Testing role-based access control",
            Priority = WorkItemPriority.Medium
        };
    }

    private async Task<Guid> CreateWorkItemAsync()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                RoleNames.Admin);

        var response = await client.PostAsJsonAsync(
            "/api/workitems",
            CreateRequest());

        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var item = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(item);

        return item.Id;
    }
}