using FlowOps.Application.Common;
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

public class WorkItemsControllerTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly CustomWebApplicationFactory _factory;

    public WorkItemsControllerTests(
    CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateAuthenticatedClient(RoleNames.Admin);
    }

    [Fact]
    public async Task GetAll_Should_Return_Ok()
    {
        // Act
        var response = await _client.GetAsync(
            "/api/workitems");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task Create_Should_Return_Created_And_Save_WorkItem()
    {
        // Arrange
        var request = new CreateWorkItemRequest
        {
            Title = "Implement authentication",
            Description = "Add JWT authentication to FlowOps",
            Priority = WorkItemPriority.High
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/workitems",
            request);

        // Assert - HTTP response
        Assert.Equal(
            HttpStatusCode.Created,
            response.StatusCode);

        var createdWorkItem = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        Assert.NotEqual(Guid.Empty, createdWorkItem.Id);

        Assert.Equal(request.Title, createdWorkItem.Title);

        Assert.Equal(
            request.Description,
            createdWorkItem.Description);

        Assert.Equal(
            request.Priority,
            createdWorkItem.Priority);

        // Assert - Database persistence
        using var scope = _factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        var savedWorkItem = await dbContext.WorkItems
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == createdWorkItem.Id);

        Assert.NotNull(savedWorkItem);

        Assert.Equal(request.Title, savedWorkItem.Title);

        Assert.Equal(
            request.Description,
            savedWorkItem.Description);

        Assert.Equal(
            request.Priority,
            savedWorkItem.Priority);
    }

    [Fact]
    public async Task GetById_Should_Return_WorkItem_When_Found()
    {
        // Arrange
        var request = new CreateWorkItemRequest
        {
            Title = "Implement dashboard",
            Description = "Create Angular dashboard",
            Priority = WorkItemPriority.High
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var createdWorkItem = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        // Act
        var response = await _client.GetAsync(
            $"/api/workitems/{createdWorkItem.Id}");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var workItem = await response.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(workItem);

        Assert.Equal(createdWorkItem.Id, workItem.Id);

        Assert.Equal(request.Title, workItem.Title);

        Assert.Equal(
            request.Description,
            workItem.Description);

        Assert.Equal(
            request.Priority,
            workItem.Priority);
    }

    [Fact]
    public async Task GetById_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync(
            $"/api/workitems/{nonExistingId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Update_Should_Return_NoContent_And_Update_WorkItem()
    {
        // Arrange
        var createRequest = new CreateWorkItemRequest
        {
            Title = "Implement authentication",
            Description = "Add JWT authentication",
            Priority = WorkItemPriority.Medium
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            createRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var createdWorkItem = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        var updateRequest = new UpdateWorkItemRequest
        {
            Title = "Implement JWT authentication",
            Description = "Add secure JWT authentication to FlowOps",
            Priority = WorkItemPriority.High
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/workitems/{createdWorkItem.Id}",
            updateRequest);

        // Assert - HTTP response
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        // Assert - Persisted changes
        var getResponse = await _client.GetAsync(
            $"/api/workitems/{createdWorkItem.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            getResponse.StatusCode);

        var updatedWorkItem = await getResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(updatedWorkItem);

        Assert.Equal(
            createdWorkItem.Id,
            updatedWorkItem.Id);

        Assert.Equal(
            updateRequest.Title,
            updatedWorkItem.Title);

        Assert.Equal(
            updateRequest.Description,
            updatedWorkItem.Description);

        Assert.Equal(
            updateRequest.Priority,
            updatedWorkItem.Priority);

        Assert.Equal(
            createdWorkItem.Status,
            updatedWorkItem.Status);
    }

    [Fact]
    public async Task Update_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        var request = new UpdateWorkItemRequest
        {
            Title = "Update nonexistent WorkItem",
            Description = "This WorkItem does not exist",
            Priority = WorkItemPriority.High
        };

        // Act
        var response = await _client.PutAsJsonAsync(
            $"/api/workitems/{nonExistingId}",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task ChangeStatus_Should_Return_NoContent_And_Update_Status()
    {
        // Arrange
        var createRequest = new CreateWorkItemRequest
        {
            Title = "Implement JWT authentication",
            Description = "Add authentication to FlowOps",
            Priority = WorkItemPriority.High
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            createRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var createdWorkItem = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        var statusRequest = new ChangeWorkItemStatusRequest
        {
            Status = WorkItemStatus.InProgress
        };

        Assert.NotEqual(
            createdWorkItem.Status,
            statusRequest.Status);

        // Act
        var response = await _client.PatchAsJsonAsync(
            $"/api/workitems/{createdWorkItem.Id}/status",
            statusRequest);

        // Assert - HTTP response
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        // Assert - Persisted changes
        var getResponse = await _client.GetAsync(
            $"/api/workitems/{createdWorkItem.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            getResponse.StatusCode);

        var updatedWorkItem = await getResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(updatedWorkItem);

        Assert.Equal(
            statusRequest.Status,
            updatedWorkItem.Status);

        Assert.Equal(
            createdWorkItem.Id,
            updatedWorkItem.Id);

        Assert.Equal(
            createdWorkItem.Title,
            updatedWorkItem.Title);

        Assert.Equal(
            createdWorkItem.Description,
            updatedWorkItem.Description);

        Assert.Equal(
            createdWorkItem.Priority,
            updatedWorkItem.Priority);
    }

    [Fact]
    public async Task ChangeStatus_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        var request = new ChangeWorkItemStatusRequest
        {
            Status = WorkItemStatus.InProgress
        };

        // Act
        var response = await _client.PatchAsJsonAsync(
            $"/api/workitems/{nonExistingId}/status",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task Delete_Should_Return_NoContent_And_Remove_WorkItem()
    {
        // Arrange
        var createRequest = new CreateWorkItemRequest
        {
            Title = "Temporary WorkItem",
            Description = "This WorkItem will be deleted",
            Priority = WorkItemPriority.Medium
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            createRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var createdWorkItem = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        // Act
        var response = await _client.DeleteAsync(
            $"/api/workitems/{createdWorkItem.Id}");

        // Assert - HTTP response
        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        // Assert - WorkItem no longer exists
        var getResponse = await _client.GetAsync(
            $"/api/workitems/{createdWorkItem.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_Should_Return_NotFound_When_WorkItem_Does_Not_Exist()
    {
        // Arrange
        var nonExistingId = Guid.NewGuid();

        // Act
        var response = await _client.DeleteAsync(
            $"/api/workitems/{nonExistingId}");

        // Assert
        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetPaged_Should_Return_Correct_PageSize()
    {
        // Arrange
        for (int i = 1; i <= 5; i++)
        {
            var request = new CreateWorkItemRequest
            {
                Title = $"Pagination Test WorkItem {i}",
                Description = "Testing pagination functionality",
                Priority = WorkItemPriority.Medium
            };

            var createResponse = await _client.PostAsJsonAsync(
                "/api/workitems",
                request);

            Assert.Equal(
                HttpStatusCode.Created,
                createResponse.StatusCode);
        }

        // Act
        var response = await _client.GetAsync(
            "/api/workitems/paged?pageNumber=1&pageSize=2");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        Assert.Equal(1, result.PageNumber);

        Assert.Equal(2, result.PageSize);

        Assert.Equal(2, result.Items.Count());

        Assert.True(result.TotalCount >= 5);

        Assert.True(result.HasNextPage);

        Assert.False(result.HasPreviousPage);
    }

    [Fact]
    public async Task GetPaged_Should_Filter_WorkItems_By_Priority()
    {
        // Arrange
        var highPriorityRequest = new CreateWorkItemRequest
        {
            Title = "High Priority Filter Test",
            Description = "Testing high priority filtering",
            Priority = WorkItemPriority.High
        };

        var lowPriorityRequest = new CreateWorkItemRequest
        {
            Title = "Low Priority Filter Test",
            Description = "Testing low priority filtering",
            Priority = WorkItemPriority.Low
        };

        var highResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            highPriorityRequest);

        var lowResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            lowPriorityRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            highResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.Created,
            lowResponse.StatusCode);

        // Act
        var response = await _client.GetAsync(
            "/api/workitems/paged?priority=High&pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        Assert.NotEmpty(result.Items);

        Assert.All(result.Items, item =>
            Assert.Equal(
                WorkItemPriority.High,
                item.Priority));
    }

    [Fact]
    public async Task GetPaged_Should_Filter_WorkItems_By_Status()
    {
        // Arrange
        var request = new CreateWorkItemRequest
        {
            Title = "Status Filter Test",
            Description = "Testing status filtering",
            Priority = WorkItemPriority.High
        };

        var createResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            request);

        Assert.Equal(
            HttpStatusCode.Created,
            createResponse.StatusCode);

        var createdWorkItem = await createResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        var statusRequest = new ChangeWorkItemStatusRequest
        {
            Status = WorkItemStatus.InProgress
        };

        var statusResponse = await _client.PatchAsJsonAsync(
            $"/api/workitems/{createdWorkItem.Id}/status",
            statusRequest);

        Assert.Equal(
            HttpStatusCode.NoContent,
            statusResponse.StatusCode);

        // Create another WorkItem with its default status
        var anotherResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            new CreateWorkItemRequest
            {
                Title = "Default Status Filter Test",
                Description = "Testing non-matching status",
                Priority = WorkItemPriority.Medium
            });

        Assert.Equal(
            HttpStatusCode.Created,
            anotherResponse.StatusCode);

        // Act
        var response = await _client.GetAsync(
            "/api/workitems/paged?status=InProgress&pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        Assert.NotEmpty(result.Items);

        Assert.All(result.Items, item =>
            Assert.Equal(
                WorkItemStatus.InProgress,
                item.Status));
    }

    [Fact]
    public async Task GetPaged_Should_Sort_WorkItems_By_Title_Ascending()
    {
        // Arrange
        var titles = new[]
        {
        "Sorting Test Charlie",
        "Sorting Test Alpha",
        "Sorting Test Bravo"
    };

        foreach (var title in titles)
        {
            var request = new CreateWorkItemRequest
            {
                Title = title,
                Description = "Testing ascending sorting",
                Priority = WorkItemPriority.Medium
            };

            var createResponse = await _client.PostAsJsonAsync(
                "/api/workitems",
                request);

            Assert.Equal(
                HttpStatusCode.Created,
                createResponse.StatusCode);
        }

        // Act
        var response = await _client.GetAsync(
            "/api/workitems/paged?sortBy=Title" +
            "&sortDescending=false&pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        Assert.True(result.Items.Count() >= 3);

        var actualTitles = result.Items
            .Select(item => item.Title)
            .ToList();

        var expectedTitles = actualTitles
            .OrderBy(title => title, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expectedTitles, actualTitles);
    }

    [Fact]
    public async Task GetPaged_Should_Sort_WorkItems_By_Title_Descending()
    {
        // Arrange
        var titles = new[]
        {
        "Descending Test Alpha",
        "Descending Test Charlie",
        "Descending Test Bravo"
    };

        foreach (var title in titles)
        {
            var request = new CreateWorkItemRequest
            {
                Title = title,
                Description = "Testing descending sorting",
                Priority = WorkItemPriority.Medium
            };

            var createResponse = await _client.PostAsJsonAsync(
                "/api/workitems",
                request);

            Assert.Equal(
                HttpStatusCode.Created,
                createResponse.StatusCode);
        }

        // Act
        var response = await _client.GetAsync(
            "/api/workitems/paged?sortBy=Title" +
            "&sortDescending=true&pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        Assert.True(result.Items.Count() >= 3);

        var actualTitles = result.Items
            .Select(item => item.Title)
            .ToList();

        var expectedTitles = actualTitles
            .OrderByDescending(title => title, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expectedTitles, actualTitles);
    }

    [Fact]
    public async Task GetPaged_Should_Search_WorkItems_By_Keyword()
    {
        // Arrange
        var keyword = $"SearchTest{Guid.NewGuid():N}";

        var matchingRequest = new CreateWorkItemRequest
        {
            Title = $"Implement authentication {keyword}",
            Description = "Add JWT authentication to FlowOps",
            Priority = WorkItemPriority.High
        };

        var nonMatchingRequest = new CreateWorkItemRequest
        {
            Title = "Create Angular dashboard",
            Description = "Implement dashboard UI",
            Priority = WorkItemPriority.Medium
        };

        var matchingResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            matchingRequest);

        var nonMatchingResponse = await _client.PostAsJsonAsync(
            "/api/workitems",
            nonMatchingRequest);

        Assert.Equal(
            HttpStatusCode.Created,
            matchingResponse.StatusCode);

        Assert.Equal(
            HttpStatusCode.Created,
            nonMatchingResponse.StatusCode);

        var createdWorkItem = await matchingResponse.Content
            .ReadFromJsonAsync<WorkItemResponse>();

        Assert.NotNull(createdWorkItem);

        // Act
        var response = await _client.GetAsync(
            $"/api/workitems/paged?search={keyword}" +
            "&pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<PaginatedResult<WorkItemResponse>>();

        Assert.NotNull(result);

        var workItem = Assert.Single(result.Items);

        Assert.Equal(createdWorkItem.Id, workItem.Id);

        Assert.Equal(matchingRequest.Title, workItem.Title);

        Assert.Equal(1, result.TotalCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetPaged_Should_Return_BadRequest_When_PageNumber_Is_Invalid(
    int pageNumber)
    {
        // Arrange
        var url = $"/api/workitems/paged?pageNumber={pageNumber}&pageSize=10";

        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData("999")]
    [InlineData("-1")]
    [InlineData("InvalidStatus")]
    public async Task GetPaged_Should_Return_BadRequest_When_Status_Is_Invalid(
    string status)
    {
        // Arrange
        var url = $"/api/workitems/paged?status={status}";

        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData("999")]
    [InlineData("-1")]
    [InlineData("InvalidPriority")]
    public async Task GetPaged_Should_Return_BadRequest_When_Priority_Is_Invalid(
    string priority)
    {
        // Arrange
        var url = $"/api/workitems/paged?priority={priority}";

        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData("InvalidField")]
    [InlineData("Description")]
    [InlineData("Unknown")]
    public async Task GetPaged_Should_Return_BadRequest_When_SortBy_Is_Invalid(
    string sortBy)
    {
        // Arrange
        var url = $"/api/workitems/paged?sortBy={sortBy}";

        // Act
        var response = await _client.GetAsync(url);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task Create_Should_Return_BadRequest_When_Title_Is_Empty(
    string title)
    {
        // Arrange
        var request = new CreateWorkItemRequest
        {
            Title = title,
            Description = "Testing invalid work item title",
            Priority = WorkItemPriority.High
        };

        // Act
        var response = await _client.PostAsJsonAsync(
            "/api/workitems",
            request);

        // Assert
        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }
}