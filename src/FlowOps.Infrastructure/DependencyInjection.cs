using FlowOps.Application.Interfaces;
using FlowOps.Infrastructure.Authentication;
using FlowOps.Infrastructure.Identity;
using FlowOps.Infrastructure.Persistence;
using FlowOps.Infrastructure.Repositories;
using FlowOps.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FlowOps.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext<FlowOpsDbContext>(options =>
            {
                var connectionString =
                    configuration.GetConnectionString("DefaultConnection")
                    ?? throw new InvalidOperationException(
                        "Database connection string is missing.");

                options.UseNpgsql(connectionString);
            });

            // ASP.NET Core Identity
            services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<FlowOpsDbContext>();

            // Repositories
            services.AddScoped<IWorkItemRepository, WorkItemRepository>();

            // JWT configuration
            services.Configure<JwtSettings>(
                configuration.GetSection(JwtSettings.SectionName));
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

            // Authentication
            services.AddScoped<IAuthService, AuthService>();

            // User management
            services.AddScoped<IUserService, UserService>();

            return services;
        }
    }
}