using FlowOps.Application.DTOs.Dashboard;
using FlowOps.Application.Interfaces;

namespace FlowOps.Application.Services;

public class DashboardService : IDashboardService
{
    private readonly IWorkItemRepository _workItemRepository;

    public DashboardService(
        IWorkItemRepository workItemRepository)
    {
        _workItemRepository = workItemRepository;
    }

    public async Task<DashboardSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        return await _workItemRepository.GetDashboardSummaryAsync(cancellationToken);
    }
}