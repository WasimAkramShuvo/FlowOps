using FlowOps.Application.Common;
using FlowOps.Application.DTOs.Dashboard;
using FlowOps.Application.Queries;
using FlowOps.Domain.Entities;

namespace FlowOps.Application.Interfaces;

public interface IWorkItemRepository
{
    Task<List<WorkItem>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<WorkItem?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<WorkItem?> GetByIdIncludingDeletedAsync(
    Guid id,
    CancellationToken cancellationToken = default);

    Task AddAsync(
        WorkItem workItem,
        CancellationToken cancellationToken = default);

    Task AddHistoryAsync(
    WorkItemHistory history,
    CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkItemHistory>> GetHistoryAsync(
    Guid workItemId,
    CancellationToken cancellationToken = default);

    void Update(WorkItem workItem);

    void Delete(WorkItem workItem);

    Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default);

    Task<PaginatedResult<WorkItem>> GetPagedAsync(
    WorkItemQueryParameters parameters,
    CancellationToken cancellationToken = default);

    Task<PaginatedResult<WorkItem>> GetDeletedPagedAsync(
    int pageNumber,
    int pageSize,
    string? search = null,
    CancellationToken cancellationToken = default);

    Task<bool> ExistsIncludingDeletedAsync(
    Guid workItemId,
    CancellationToken cancellationToken = default);

    Task<DashboardSummaryResponse> GetDashboardSummaryAsync(
    CancellationToken cancellationToken = default);
}