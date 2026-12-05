using FlowOps.Application.Common.Constants;
using FlowOps.Application.Interfaces;
using FlowOps.Infrastructure.Authentication;
using FlowOps.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using Testcontainers.PostgreSql;

namespace FlowOps.Integration.Tests.Fixtures;

public class CustomWebApplicationFactory
    : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgresContainer =
        new PostgreSqlBuilder()
            .WithImage("postgres:16-alpine")
            .WithDatabase("flowops_test")
            .WithUsername("postgres")
            .WithPassword("postgres")
            .Build();

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // JWT configuration for integration tests only
        builder.ConfigureServices(services =>
        {
            services.PostConfigure<JwtSettings>(options =>
            {
                options.Issuer = "FlowOps.Testing";
                options.Audience = "FlowOps.Testing.Client";

                options.SecretKey = Convert.ToBase64String(
                    RandomNumberGenerator.GetBytes(32));
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<
                DbContextOptions<FlowOpsDbContext>>();

            services.RemoveAll<
                IDbContextOptionsConfiguration<FlowOpsDbContext>>();

            services.RemoveAll<FlowOpsDbContext>();

            services.AddDbContext<FlowOpsDbContext>(options =>
                options.UseNpgsql(
                    _postgresContainer.GetConnectionString()));
        });
    }

    public HttpClient CreateAuthenticatedClient(
    string role = RoleNames.Admin,
    Guid? userId = null)
    {
        using var scope = Services.CreateScope();

        var tokenGenerator = scope.ServiceProvider
            .GetRequiredService<IJwtTokenGenerator>();

        var authenticatedUserId = userId ?? Guid.NewGuid();

        var token = tokenGenerator.GenerateToken(
            authenticatedUserId,
            $"{authenticatedUserId:N}@flowops.test",
            new[] { role });

        var client = CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    public async Task InitializeAsync()
    {
        await _postgresContainer.StartAsync();

        using var scope = Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<FlowOpsDbContext>();

        await dbContext.Database.MigrateAsync();

        // Seed roles for authentication integration tests
        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        string[] roles =
        {
        RoleNames.Admin,
        RoleNames.Manager,
        RoleNames.Member
    };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole<Guid>(role));

                if (!result.Succeeded)
                {
                    var errors = string.Join(
                        "; ",
                        result.Errors.Select(x => x.Description));

                    throw new InvalidOperationException(
                        $"Failed to seed role '{role}': {errors}");
                }
            }
        }
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            await _postgresContainer.DisposeAsync();
        }
    }
}