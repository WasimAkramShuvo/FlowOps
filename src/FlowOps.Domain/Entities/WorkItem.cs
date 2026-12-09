using FlowOps.Domain.Enums;

namespace FlowOps.Domain.Entities;

public class WorkItem
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public WorkItemStatus Status { get; private set; }
        = WorkItemStatus.Todo;

    public WorkItemPriority Priority { get; private set; }
        = WorkItemPriority.Medium;

    public Guid? AssignedToUserId { get; private set; }

    public DateTime CreatedAt { get; private set; }
        = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    private WorkItem()
    {
        // Required by EF Core
    }

    public WorkItem(
        string title,
        string? description,
        WorkItemPriority priority)
    {
        SetTitle(title);
        Description = description;
        Priority = priority;
    }

    public void Update(
        string title,
        string? description,
        WorkItemPriority priority)
    {
        SetTitle(title);
        Description = description;
        Priority = priority;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeStatus(WorkItemStatus status)
    {
        if (!Enum.IsDefined(status))
            throw new ArgumentOutOfRangeException(nameof(status));

        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }

    public void AssignTo(Guid userId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "Assigned user ID cannot be empty.",
                nameof(userId));
        }

        if (AssignedToUserId == userId)
            return;

        AssignedToUserId = userId;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Unassign()
    {
        if (AssignedToUserId is null)
            return;

        AssignedToUserId = null;
        UpdatedAt = DateTime.UtcNow;
    }

    private void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException(
                "Work item title is required.",
                nameof(title));

        if (title.Length > 200)
            throw new ArgumentException(
                "Work item title cannot exceed 200 characters.",
                nameof(title));

        Title = title.Trim();
    }

    public void SoftDelete()
    {
        if (IsDeleted)
        {
            return;
        }

        var deletedAt = DateTime.UtcNow;

        IsDeleted = true;
        DeletedAt = deletedAt;
        UpdatedAt = deletedAt;
    }

    public void Restore()
    {
        if (!IsDeleted)
        {
            return;
        }

        IsDeleted = false;
        DeletedAt = null;
        UpdatedAt = DateTime.UtcNow;
    }
}