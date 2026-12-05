
using FlowOps.Domain.Enums;

namespace FlowOps.Domain.Entities
{
    public sealed class WorkItemHistory
    {
        public Guid Id { get; private set; }

        public Guid WorkItemId { get; private set; }

        public Guid ChangedByUserId { get; private set; }

        public WorkItemHistoryAction Action { get; private set; }

        public string? OldValue { get; private set; }

        public string? NewValue { get; private set; }

        public DateTime CreatedAt { get; private set; }

        // Required by EF Core
        private WorkItemHistory()
        {
        }

        public WorkItemHistory(
            Guid workItemId,
            Guid changedByUserId,
            WorkItemHistoryAction action,
            string? oldValue = null,
            string? newValue = null)
        {
            if (workItemId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Work item ID cannot be empty.",
                    nameof(workItemId));
            }

            if (changedByUserId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Changed by user ID cannot be empty.",
                    nameof(changedByUserId));
            }

            if (!Enum.IsDefined(action))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(action),
                    "Invalid work item history action.");
            }

            Id = Guid.NewGuid();
            WorkItemId = workItemId;
            ChangedByUserId = changedByUserId;
            Action = action;
            OldValue = oldValue;
            NewValue = newValue;
            CreatedAt = DateTime.UtcNow;
        }
    }
}
