using FlowOps.Application.DTOs.Dashboard;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Services;
using Moq;

namespace FlowOps.Application.Tests.Services;

public class DashboardServiceTests
{
    private readonly Mock<IWorkItemRepository> _repositoryMock;
    private readonly DashboardService _service;

    public DashboardServiceTests()
    {
        _repositoryMock = new Mock<IWorkItemRepository>();

        _service = new DashboardService(
            _repositoryMock.Object);
    }

    [Fact]
    public async Task GetSummaryAsync_ShouldReturnDashboardSummary()
    {
        // Arrange
        var expected = new DashboardSummaryResponse
        {
            TotalWorkItems = 10,

            TodoCount = 3,
            InProgressCount = 2,
            CompletedCount = 4,
            CancelledCount = 1,

            LowPriorityCount = 2,
            MediumPriorityCount = 4,
            HighPriorityCount = 3,
            CriticalPriorityCount = 1,

            AssignedCount = 7,
            UnassignedCount = 3
        };

        _repositoryMock
            .Setup(x => x.GetDashboardSummaryAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        // Act
        var result = await _service.GetSummaryAsync();

        // Assert
        Assert.NotNull(result);

        Assert.Equal(10, result.TotalWorkItems);

        Assert.Equal(3, result.TodoCount);
        Assert.Equal(2, result.InProgressCount);
        Assert.Equal(4, result.CompletedCount);
        Assert.Equal(1, result.CancelledCount);

        Assert.Equal(2, result.LowPriorityCount);
        Assert.Equal(4, result.MediumPriorityCount);
        Assert.Equal(3, result.HighPriorityCount);
        Assert.Equal(1, result.CriticalPriorityCount);

        Assert.Equal(7, result.AssignedCount);
        Assert.Equal(3, result.UnassignedCount);

        _repositoryMock.Verify(
            x => x.GetDashboardSummaryAsync(
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenRepositoryReturnsEmptySummary_ShouldReturnZeroCounts()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetDashboardSummaryAsync(
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DashboardSummaryResponse());

        // Act
        var result = await _service.GetSummaryAsync();

        // Assert
        Assert.NotNull(result);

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

    [Fact]
    public async Task GetSummaryAsync_ShouldForwardCancellationToken()
    {
        // Arrange
        using var cancellationTokenSource =
            new CancellationTokenSource();

        var cancellationToken =
            cancellationTokenSource.Token;

        _repositoryMock
            .Setup(x => x.GetDashboardSummaryAsync(
                cancellationToken))
            .ReturnsAsync(new DashboardSummaryResponse());

        // Act
        await _service.GetSummaryAsync(cancellationToken);

        // Assert
        _repositoryMock.Verify(
            x => x.GetDashboardSummaryAsync(
                cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task GetSummaryAsync_WhenRepositoryThrowsException_ShouldPropagateException()
    {
        // Arrange
        var expectedException = new InvalidOperationException(
            "Database operation failed.");

        _repositoryMock
            .Setup(x => x.GetDashboardSummaryAsync(
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(expectedException);

        // Act
        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _service.GetSummaryAsync());

        // Assert
        Assert.Same(expectedException, exception);
    }
}