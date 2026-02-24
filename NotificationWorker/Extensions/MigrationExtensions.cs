using Microsoft.EntityFrameworkCore;
using NotificationWorker.Data.Models;

namespace NotificationWorker.Extensions;

internal static class MigrationExtensions
{
    internal static void ApplyMigrations(
        this IHost host)
    {
        using var scope = host
            .Services
            .CreateScope();
        
        var dbContext = scope
            .ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
            
        var logger = scope
            .ServiceProvider
            .GetRequiredService<ILogger<Program>>();
        
        try
        {
                
            logger.LogInformation("Applying migrations...");
                
            dbContext
                .Database
                .Migrate();
                
            logger.LogInformation("Migrations applied successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to apply migrations");
            throw;
        }
    }
}