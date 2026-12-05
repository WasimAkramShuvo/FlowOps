using FlowOps.Domain.Enums;

namespace FlowOps.Application.DTOs.WorkItems;

public class WorkItemHistoryResponse
{
    public Guid Id { get; set; }

    public Guid WorkItemId { get; set; }

    public Guid ChangedByUserId { get; set; }

    public WorkItemHistoryAction Action { get; set; }

    public string? OldValue { get; set; }

    public string? NewValue { get; set; }

    public DateTime CreatedAt { get; set; }
}