using System.ComponentModel.DataAnnotations;

namespace FlowOps.Application.DTOs.Users;

public sealed class UpdateUserRoleRequest
{
    [Required]
    public string Role { get; init; } = string.Empty;
}