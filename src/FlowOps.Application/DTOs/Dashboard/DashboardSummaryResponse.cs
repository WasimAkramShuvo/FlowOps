namespace FlowOps.Application.DTOs.Dashboard;

public sealed class DashboardSummaryResponse
{
    public int TotalWorkItems { get; init; }

    // Status statistics
    public int TodoCount { get; init; }
    public int InProgressCount { get; init; }
    public int CompletedCount { get; init; }
    public int CancelledCount { get; init; }

    // Priority statistics
    public int LowPriorityCount { get; init; }
    public int MediumPriorityCount { get; init; }
    public int HighPriorityCount { get; init; }
    public int CriticalPriorityCount { get; init; }

    // Assignment statistics
    public int AssignedCount { get; init; }
    public int UnassignedCount { get; init; }
}