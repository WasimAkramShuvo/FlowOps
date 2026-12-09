namespace FlowOps.Domain.Enums
{
    public enum WorkItemHistoryAction
    {
        Created = 1,
        Updated = 2,
        StatusChanged = 3,
        PriorityChanged = 4,
        Assigned = 5,
        Unassigned = 6,
        Reassigned = 7,
        Deleted = 8,
        Restored = 9
    }
}