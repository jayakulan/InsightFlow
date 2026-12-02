using InsightFlow.Application.DTOs.Workspace;
using InsightFlow.Application.Interfaces;
using InsightFlow.Domain.Entities;
using InsightFlow.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace InsightFlow.Infrastructure.Persistence;

public static class DbInitializer
{
    public const string DemoEmail = "demo@insightflow.ai";
    public const string DemoPassword = "InsightFlow123!";

    public static async Task InitializeAsync(
        IServiceProvider serviceProvider,
        bool seedDemoData = false,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var configuration = services.GetRequiredService<IConfiguration>();
        var dbContext = services.GetRequiredService<InsightFlowDbContext>();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connectionString))
        {
            await EnsureDatabaseExistsAsync(connectionString, logger, cancellationToken);
        }

        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        if (seedDemoData)
        {
            await SeedDemoUserAsync(services, logger, cancellationToken);
        }
    }

    private static async Task EnsureDatabaseExistsAsync(
        string connectionString,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        var targetDatabase = builder.Database;
        if (string.IsNullOrWhiteSpace(targetDatabase))
        {
            return;
        }

        builder.Database = "postgres";
        await using var conn = new NpgsqlConnection(builder.ConnectionString);
        await conn.OpenAsync(cancellationToken);

        await using var checkCmd = new NpgsqlCommand(
            "SELECT 1 FROM pg_database WHERE datname = @name", conn);
        checkCmd.Parameters.AddWithValue("name", targetDatabase);
        var exists = await checkCmd.ExecuteScalarAsync(cancellationToken) is not null;

        if (!exists)
        {
            var safeDbName = targetDatabase.Replace("\"", "\"\"");
            await using var createCmd = new NpgsqlCommand(
                $"CREATE DATABASE \"{safeDbName}\"", conn);
            await createCmd.ExecuteNonQueryAsync(cancellationToken);
            logger.LogInformation("Created PostgreSQL database '{Database}'.", targetDatabase);
        }
    }

    private static async Task SeedDemoUserAsync(
        IServiceProvider services,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var workspaceService = services.GetRequiredService<IWorkspaceService>();

        var existing = await userManager.FindByEmailAsync(DemoEmail);
        if (existing is not null)
        {
            return;
        }

        var demoUser = new ApplicationUser
        {
            UserName = DemoEmail,
            Email = DemoEmail,
            FullName = "Alex Morgan",
            EmailConfirmed = true,
            PreferredTheme = "dark",
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(demoUser, DemoPassword);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
            logger.LogWarning("Failed to seed demo user: {Errors}", errors);
            return;
        }

        await workspaceService.CreateWorkspaceAsync(
            demoUser.Id,
            new CreateWorkspaceRequest(
                "Acme Retail Analytics",
                "Default seeded workspace for development"),
            cancellationToken);

        logger.LogInformation(
            "Seeded development demo user '{Email}' with default workspace.",
            DemoEmail);
    }
}
