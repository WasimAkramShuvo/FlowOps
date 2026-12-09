using FlowOps.Application.Common;
using FlowOps.Application.DTOs.WorkItems;
using FlowOps.Application.Interfaces;
using FlowOps.Application.Mappings;
using FlowOps.Application.Queries;
using FlowOps.Domain.Entities;
using FlowOps.Domain.Enums;

namespace FlowOps.Application.Services
{
    public class WorkItemService
    {
        private readonly IWorkItemRepository _repository;
        private readonly IUserService _userService;

        public WorkItemService(
            IWorkItemRepository repository,
            IUserService userService)
        {
            _repository = repository;
            _userService = userService;
        }

        public async Task<PaginatedResult<WorkItemResponse>> GetPagedAsync(WorkItemQueryParameters parameters, CancellationToken cancellationToken = default)
        {
            var result = await _repository.GetPagedAsync(
                parameters,
                cancellationToken);

            return new PaginatedResult<WorkItemResponse>
            {
                Items = result.Items
                    .Select(item => item.ToResponse())
                    .ToList(),

                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            };
        }

        public async Task<PaginatedResult<DeletedWorkItemResponse>>
            GetDeletedPagedAsync(
                WorkItemQueryParameters parameters,
                CancellationToken cancellationToken = default)
        {
            var result = await _repository.GetDeletedPagedAsync(
                parameters.PageNumber,
                parameters.PageSize,
                parameters.Search,
                cancellationToken);

            return new PaginatedResult<DeletedWorkItemResponse>
            {
                Items = result.Items
                    .Select(item => item.ToDeletedResponse())
                    .ToList(),

                PageNumber = result.PageNumber,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount
            };
        }


        public async Task<PaginatedResult<WorkItemResponse>> GetMyWorkItemsAsync(Guid userId, WorkItemQueryParameters parameters, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException(
                    "User ID cannot be empty.",
                    nameof(userId));
            }

            var myParameters = new WorkItemQueryParameters
            {
                PageNumber = parameters.PageNumber,
                PageSize = parameters.PageSize,
                Status = parameters.Status,
                Priority = parameters.Priority,
                Search = parameters.Search,
                SortBy = parameters.SortBy,
                SortDescending = parameters.SortDescending,
                AssignedToUserId = userId,
                IsAssigned = true
            };

            return await GetPagedAsync(
                myParameters,
                cancellationToken);
        }

        public async Task<List<WorkItemResponse>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var items = await _repository.GetAllAsync(
                cancellationToken);

            return items
                .Select(item => item.ToResponse())
                .ToList();
        }

        public async Task<WorkItemResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var item = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            return item?.ToResponse();
        }

        public async Task<IReadOnlyList<WorkItemHistoryResponse>?> GetHistoryAsync(Guid workItemId, CancellationToken cancellationToken = default)
        {
            var exists = await _repository.ExistsIncludingDeletedAsync(
                workItemId,
                cancellationToken);

            if (!exists)
            {
                return null;
            }

            var histories = await _repository.GetHistoryAsync(
                workItemId,
                cancellationToken);

            return histories
                .Select(history => new WorkItemHistoryResponse
                {
                    Id = history.Id,
                    WorkItemId = history.WorkItemId,
                    ChangedByUserId = history.ChangedByUserId,
                    Action = history.Action,
                    OldValue = history.OldValue,
                    NewValue = history.NewValue,
                    CreatedAt = history.CreatedAt
                })
                .ToList();
        }

        public async Task<WorkItemResponse> CreateAsync(CreateWorkItemRequest request, Guid changedByUserId, CancellationToken cancellationToken = default)
        {
            if (changedByUserId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Changed by user ID cannot be empty.",
                    nameof(changedByUserId));
            }

            var workItem = new WorkItem(
                request.Title,
                request.Description,
                request.Priority);

            await _repository.AddAsync(
                workItem,
                cancellationToken);

            var history = new WorkItemHistory(
                workItem.Id,
                changedByUserId,
                WorkItemHistoryAction.Created,
                oldValue: null,
                newValue: workItem.Title);

            await _repository.AddHistoryAsync(
                history,
                cancellationToken);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return workItem.ToResponse();
        }


        public async Task<bool> UpdateAsync(Guid id, string title, string? description, WorkItemPriority priority, CancellationToken cancellationToken = default)
        {
            var workItem = await _repository.GetByIdAsync(
                id, cancellationToken);

            if (workItem is null)
                return false;

            workItem.Update(title, description, priority);

            _repository.Update(workItem);

            await _repository.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> ChangeStatusAsync(
            Guid id,
            WorkItemStatus status,
            CancellationToken cancellationToken = default)
        {
            var workItem = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (workItem is null)
                return false;

            workItem.ChangeStatus(status);

            _repository.Update(workItem);

            await _repository.SaveChangesAsync(cancellationToken);

            return true;
        }

        public async Task<bool> AssignAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
        {
            if (userId == Guid.Empty)
            {
                throw new ArgumentException(
                    "User ID cannot be empty.",
                    nameof(userId));
            }

            var workItem = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (workItem is null)
                return false;

            var user = await _userService.GetByIdAsync(
                userId,
                cancellationToken);

            if (user is null)
            {
                throw new KeyNotFoundException(
                    $"User with ID '{userId}' was not found.");
            }

            workItem.AssignTo(userId);

            _repository.Update(workItem);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> UnassignAsync(Guid id, CancellationToken cancellationToken = default)
        {
            var workItem = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (workItem is null)
                return false;

            workItem.Unassign();

            _repository.Update(workItem);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<bool> DeleteAsync(Guid id, Guid changedByUserId, CancellationToken cancellationToken = default)
        {
            if (changedByUserId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Changed by user ID cannot be empty.",
                    nameof(changedByUserId));
            }

            var workItem = await _repository.GetByIdAsync(
                id,
                cancellationToken);

            if (workItem is null)
                return false;

            _repository.Delete(workItem);

            var history = new WorkItemHistory(
                workItem.Id,
                changedByUserId,
                WorkItemHistoryAction.Deleted,
                oldValue: workItem.Title,
                newValue: null);

            await _repository.AddHistoryAsync(
                history,
                cancellationToken);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        public async Task<RestoreWorkItemResult> RestoreAsync(Guid id, Guid changedByUserId, CancellationToken cancellationToken = default)
        {
            if (changedByUserId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Changed by user ID cannot be empty.",
                    nameof(changedByUserId));
            }

            var workItem =
                await _repository.GetByIdIncludingDeletedAsync(
                    id,
                    cancellationToken);

            if (workItem is null)
            {
                return RestoreWorkItemResult.NotFound;
            }

            if (!workItem.IsDeleted)
            {
                return RestoreWorkItemResult.AlreadyActive;
            }

            workItem.Restore();

            var history = new WorkItemHistory(
                workItem.Id,
                changedByUserId,
                WorkItemHistoryAction.Restored,
                null,
                workItem.Title);

            await _repository.AddHistoryAsync(
                history,
                cancellationToken);

            await _repository.SaveChangesAsync(
                cancellationToken);

            return RestoreWorkItemResult.Success;
        }
    }
}
