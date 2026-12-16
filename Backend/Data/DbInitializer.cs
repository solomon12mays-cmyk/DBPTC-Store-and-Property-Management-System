using DbptcSpms.Api.Configuration;
using DbptcSpms.Api.Domain.Entities;
using DbptcSpms.Api.Domain.Enums;
using DbptcSpms.Api.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DbptcSpms.Api.Data;

/// <summary>
/// Applies pending relational migrations (when configured) and seeds default security settings
/// plus an initial System Administrator account if none exists.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var seedOptions = scope.ServiceProvider.GetRequiredService<IOptions<SeedOptions>>().Value;
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        if (seedOptions.AutoMigrate && dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync(ct);
        }

        if (!seedOptions.Enabled)
        {
            return;
        }

        if (!await dbContext.SecuritySettings.AnyAsync(ct))
        {
            dbContext.SecuritySettings.Add(new SecuritySettings
            {
                PasswordExpiryDays = 90,
                MaxLoginAttempts = 5,
                MinRejectionWordCount = 50,
                TempPasswordValidityHours = 24
            });
            await dbContext.SaveChangesAsync(ct);
            logger.LogInformation("Seeded default security settings.");
        }

        if (!await dbContext.WorkflowStepConfigs.AnyAsync(ct))
        {
            dbContext.WorkflowStepConfigs.AddRange(WorkflowConfigService.CreateDefaultSteps());
            await dbContext.SaveChangesAsync(ct);
            logger.LogInformation("Seeded default REQUISITION workflow steps.");
        }

        if (!await dbContext.Users.AnyAsync(u => u.Role == Role.SYSTEM_ADMIN, ct))
        {
            if (string.IsNullOrWhiteSpace(seedOptions.AdminPassword))
            {
                logger.LogWarning("Seed.Enabled is true, but Seed.AdminPassword is empty. Skipping initial System Admin creation.");
                return;
            }

            dbContext.Users.Add(new User
            {
                Username = seedOptions.AdminUsername.Trim(),
                Email = seedOptions.AdminEmail.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(seedOptions.AdminPassword),
                FullName = seedOptions.AdminFullName.Trim(),
                FatherName = seedOptions.AdminFatherName.Trim(),
                Role = Role.SYSTEM_ADMIN,
                Active = true,
                MustChangePassword = true,
                PasswordChangedAt = DateTimeOffset.UtcNow
            });
            await dbContext.SaveChangesAsync(ct);
            logger.LogInformation("Seeded initial SYSTEM_ADMIN account '{Username}' (MustChangePassword=true).", seedOptions.AdminUsername.Trim());
        }
    }
}
