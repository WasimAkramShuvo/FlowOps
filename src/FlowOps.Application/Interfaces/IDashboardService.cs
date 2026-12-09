using FlowOps.Application.DTOs.Dashboard;

namespace FlowOps.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(
        CancellationToken cancellationToken = default);
}