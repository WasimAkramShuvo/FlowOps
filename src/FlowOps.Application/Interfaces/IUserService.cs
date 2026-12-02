using FlowOps.Application.DTOs.Users;

namespace FlowOps.Application.Interfaces;

public interface IUserService
{
    Task<IReadOnlyCollection<UserResponse>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<UserResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<UserResponse> UpdateRoleAsync(
        Guid userId,
        string role,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
}