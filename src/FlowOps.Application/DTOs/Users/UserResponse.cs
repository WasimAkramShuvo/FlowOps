namespace FlowOps.Application.DTOs.Users;

public sealed class UserResponse
{
    public Guid Id { get; init; }

    public string Email { get; init; } = string.Empty;

    public string? FirstName { get; init; }

    public string? LastName { get; init; }

    public IReadOnlyCollection<string> Roles { get; init; }
        = Array.Empty<string>();
}