using FlowOps.Application.Common;
using FlowOps.Application.DTOs.Dashboard;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Queries;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;
using FlowOps.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowOps.Infrastructure.Repositories;

public class WorkItemRepository : IWorkItemRepository
{
    private readonly FlowOpsDbContext _context;

    public WorkItemRepository(FlowOpsDbContext context)
    {
        _context = context;
    }

    public async Task<PaginatedResult<WorkItem>> GetPagedAsync(WorkItemQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        if (parameters.PageNumber < 1)
            throw new ArgumentException(
                "Page number must be greater than zero.");

        if (parameters.PageSize < 1)
            throw new ArgumentException(
                "Page size must be greater than zero.");

        IQueryable<WorkItem> query = _context.WorkItems
            .AsNoTracking();

        // Filtering by status
        if (parameters.Status.HasValue)
        {
            if (!Enum.IsDefined(parameters.Status.Value))
                throw new ArgumentException("Invalid status value.");

            query = query.Where(x =>
                x.Status == parameters.Status.Value);
        }

        // Filtering by priority
        if (parameters.Priority.HasValue)
        {
            if (!Enum.IsDefined(parameters.Priority.Value))
                throw new ArgumentException("Invalid priority value.");

            query = query.Where(x =>
                x.Priority == parameters.Priority.Value);
        }

        // Search filtering
        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var search = parameters.Search.Trim();

            query = query.Where(x =>
                EF.Functions.ILike(x.Title, $"%{search}%") ||
                (x.Description != null &&
                 EF.Functions.ILike(x.Description, $"%{search}%")));
        }

        // Filtering by assigned user
        if (parameters.AssignedToUserId.HasValue)
        {
            if (parameters.AssignedToUserId.Value == Guid.Empty)
            {
                throw new ArgumentException(
                    "Assigned user ID cannot be empty.");
            }

            query = query.Where(x =>
                x.AssignedToUserId == parameters.AssignedToUserId.Value);
        }

        // Filtering by assignment status
        if (parameters.IsAssigned.HasValue)
        {
            if (parameters.IsAssigned.Value)
            {
                query = query.Where(x =>
                    x.AssignedToUserId != null);
            }
            else
            {
                query = query.Where(x =>
                    x.AssignedToUserId == null);
            }
        }

        // Count filtered records before pagination
        var totalCount = await query.CountAsync(cancellationToken);

        // Sorting with deterministic ID tie-breaker
        query = (parameters.SortBy?.ToLowerInvariant(),
                 parameters.SortDescending) switch
        {
            ("title", false) => query
                .OrderBy(x => x.Title).ThenBy(x => x.Id),

            ("title", true) => query
                .OrderByDescending(x => x.Title).ThenBy(x => x.Id),

            ("priority", false) => query
                .OrderBy(x => x.Priority).ThenBy(x => x.Id),

            ("priority", true) => query
                .OrderByDescending(x => x.Priority).ThenBy(x => x.Id),

            ("createdat", false) => query
                .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id),

            ("createdat", true) => query
                .OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id),

            _ => throw new ArgumentException(
                "SortBy must be Title, Priority, or CreatedAt.")
        };

        var items = await query
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<WorkItem>
        {
            Items = items,
            PageNumber = parameters.PageNumber,
            PageSize = parameters.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<List<WorkItem>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.WorkItems
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<DashboardSummaryResponse> GetDashboardSummaryAsync(CancellationToken cancellationToken = default)
    {
        var summary = await _context.WorkItems
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .GroupBy(x => 1)
            .Select(g => new DashboardSummaryResponse
            {
                TotalWorkItems = g.Count(),

                TodoCount = g.Count(x =>
                    x.Status == WorkItemStatus.Todo),

                InProgressCount = g.Count(x =>
                    x.Status == WorkItemStatus.InProgress),

                CompletedCount = g.Count(x =>
                    x.Status == WorkItemStatus.Completed),

                CancelledCount = g.Count(x =>
                    x.Status == WorkItemStatus.Cancelled),

                LowPriorityCount = g.Count(x =>
                    x.Priority == WorkItemPriority.Low),

                MediumPriorityCount = g.Count(x =>
                    x.Priority == WorkItemPriority.Medium),

                HighPriorityCount = g.Count(x =>
                    x.Priority == WorkItemPriority.High),

                CriticalPriorityCount = g.Count(x =>
                    x.Priority == WorkItemPriority.Critical),

                AssignedCount = g.Count(x =>
                    x.AssignedToUserId != null),

                UnassignedCount = g.Count(x =>
                    x.AssignedToUserId == null)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return summary ?? new DashboardSummaryResponse();
    }

    public async Task<PaginatedResult<WorkItem>> GetDeletedPagedAsync(int pageNumber, int pageSize, string? search = null, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            throw new ArgumentException(
                "Page number must be greater than zero.");

        if (pageSize < 1)
            throw new ArgumentException(
                "Page size must be greater than zero.");

        IQueryable<WorkItem> query = _context.WorkItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.IsDeleted);

        // Case-insensitive search filtering
        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            query = query.Where(x =>
                EF.Functions.ILike(x.Title, $"%{searchTerm}%") ||
                (x.Description != null &&
                 EF.Functions.ILike(
                     x.Description, $"%{searchTerm}%")));
        }

        // Count deleted records before pagination
        var totalCount = await query.CountAsync(cancellationToken);

        // Calculate pagination offset safely
        var offset = (long)(pageNumber - 1) * pageSize;

        if (offset > int.MaxValue)
            throw new ArgumentException(
                "Pagination offset is too large.");

        // Most recently deleted items first
        var items = await query
            .OrderByDescending(x => x.DeletedAt)
            .ThenBy(x => x.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PaginatedResult<WorkItem>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }


    public async Task<WorkItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.WorkItems
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task<WorkItem?> GetByIdIncludingDeletedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.WorkItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);
    }

    public async Task AddAsync(WorkItem workItem, CancellationToken cancellationToken = default)
    {
        await _context.WorkItems.AddAsync(
            workItem,
            cancellationToken);
    }

    public async Task AddHistoryAsync(WorkItemHistory history, CancellationToken cancellationToken = default)
    {
        await _context.WorkItemHistories.AddAsync(
            history,
            cancellationToken);
    }

    public async Task<IReadOnlyList<WorkItemHistory>> GetHistoryAsync(Guid workItemId, CancellationToken cancellationToken = default)
    {
        return await _context.WorkItemHistories
            .AsNoTracking()
            .Where(x => x.WorkItemId == workItemId)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public void Update(WorkItem workItem)
    {
        _context.WorkItems.Update(workItem);
    }

    public void Delete(WorkItem workItem)
    {
        workItem.SoftDelete();
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsIncludingDeletedAsync(Guid workItemId, CancellationToken cancellationToken = default)
    {
        return await _context.WorkItems
            .IgnoreQueryFilters()
            .AnyAsync(
                x => x.Id == workItemId,
                cancellationToken);
    }
}