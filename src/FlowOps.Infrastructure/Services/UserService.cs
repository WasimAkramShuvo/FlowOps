using FlowOps.Application.Common.Constants;
using FlowOps.Application.DTOs.Users;
using FlowOps.Application.Interfaces;
using FlowOps.Infrastructure.Identity;
using FlowOps.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace FlowOps.Infrastructure.Services;

public sealed class UserService : IUserService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly FlowOpsDbContext _dbContext;

    private static readonly string[] AllowedRoles =
    {
        RoleNames.Admin,
        RoleNames.Manager,
        RoleNames.Member
    };

    public UserService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        FlowOpsDbContext dbContext)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<UserResponse>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _userManager.Users
            .AsNoTracking()
            .OrderBy(x => x.Email)
            .ToListAsync(cancellationToken);

        var responses = new List<UserResponse>();

        foreach (var user in users)
        {
            cancellationToken.ThrowIfCancellationRequested();

            responses.Add(await MapToResponseAsync(user));
        }

        return responses;
    }

    public async Task<UserResponse?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _userManager.FindByIdAsync(
            id.ToString());

        if (user is null)
        {
            return null;
        }

        return await MapToResponseAsync(user);
    }

    public async Task<UserResponse> UpdateRoleAsync(
        Guid userId,
        string role,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            throw new ArgumentException(
                "Role is required.");
        }

        var normalizedRole = AllowedRoles.FirstOrDefault(x =>
            string.Equals(
                x,
                role.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (normalizedRole is null)
        {
            throw new ArgumentException(
                "Invalid role. Allowed roles are Admin, Manager and Member.");
        }

        if (userId == currentUserId)
        {
            throw new ArgumentException(
                "You cannot change your own role.");
        }

        await using var transaction =
            await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

        var currentUser = await _userManager.FindByIdAsync(
            currentUserId.ToString());

        if (currentUser is null ||
            !await _userManager.IsInRoleAsync(
                currentUser, RoleNames.Admin))
        {
            throw new UnauthorizedAccessException(
                "Administrator privileges are required.");
        }

        var user = await _userManager.FindByIdAsync(
            userId.ToString());

        if (user is null)
        {
            throw new KeyNotFoundException(
                "User not found.");
        }

        if (!await _roleManager.RoleExistsAsync(normalizedRole))
        {
            throw new InvalidOperationException(
                "The requested role has not been configured.");
        }

        var currentRoles = await _userManager.GetRolesAsync(user);

        if (currentRoles.Count == 1 &&
            currentRoles.Contains(normalizedRole))
        {
            await transaction.CommitAsync(cancellationToken);

            return await MapToResponseAsync(user);
        }

        if (currentRoles.Contains(RoleNames.Admin) &&
            normalizedRole != RoleNames.Admin)
        {
            var admins = await _userManager.GetUsersInRoleAsync(
                RoleNames.Admin);

            if (admins.Count <= 1)
            {
                throw new ArgumentException(
                    "The last administrator cannot be removed.");
            }
        }

        if (currentRoles.Count > 0)
        {
            var removeResult =
                await _userManager.RemoveFromRolesAsync(
                    user,
                    currentRoles);

            EnsureSucceeded(removeResult);
        }

        var addResult = await _userManager.AddToRoleAsync(
            user,
            normalizedRole);

        EnsureSucceeded(addResult);

        var stampResult =
            await _userManager.UpdateSecurityStampAsync(user);

        EnsureSucceeded(stampResult);

        var response = await MapToResponseAsync(user);

        await transaction.CommitAsync(cancellationToken);

        return response;
    }

    private async Task<UserResponse> MapToResponseAsync(
        ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        return new UserResponse
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = roles.ToArray()
        };
    }

    private static void EnsureSucceeded(
        IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = string.Join(
            "; ",
            result.Errors.Select(x => x.Description));

        throw new InvalidOperationException(errors);
    }
}