using FlowOps.Application.Common.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace FlowOps.Infrastructure.Identity;

public static class AdminSeeder
{
    public static async Task SeedAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var enabled = bool.TryParse(
            configuration["AdminSeed:Enabled"],
            out var isEnabled) && isEnabled;

        if (!enabled)
        {
            return;
        }

        var existingAdmins =
            await userManager.GetUsersInRoleAsync(
                RoleNames.Admin);

        if (existingAdmins.Count > 0)
        {
            return;
        }

        var email = configuration["AdminSeed:Email"];
        var password = configuration["AdminSeed:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Admin seed credentials are missing.");
        }

        var existingUser =
            await userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            throw new InvalidOperationException(
                "The configured admin email is already in use.");
        }

        var admin = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email
        };

        var createResult =
            await userManager.CreateAsync(admin, password);

        if (!createResult.Succeeded)
        {
            var errors = string.Join(
                "; ",
                createResult.Errors.Select(
                    error => error.Description));

            throw new InvalidOperationException(
                $"Failed to create initial admin: {errors}");
        }

        var roleResult =
            await userManager.AddToRoleAsync(
                admin,
                RoleNames.Admin);

        if (!roleResult.Succeeded)
        {
            var deleteResult =
                await userManager.DeleteAsync(admin);

            if (!deleteResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Admin role assignment and account cleanup failed. Manual intervention is required.");
            }

            throw new InvalidOperationException(
                "Failed to assign the Admin role.");
        }
    }
}