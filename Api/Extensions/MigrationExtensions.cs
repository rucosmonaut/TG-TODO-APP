using Api.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Extensions;

internal static class MigrationExtensions
{
    internal static void ApplyMigrations(
        this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        
        var dbContext = scope
            .ServiceProvider
            .GetRequiredService<ApplicationDbContext>();
            
        var logger = scope
            .ServiceProvider
            .GetRequiredService<ILogger<Program>>();
    
        try
        {
            logger.LogInformation("Starting database migration...");
                
            if (dbContext.Database.CanConnect())
            {
                logger.LogInformation("Database connection successful");
            }
                
            dbContext
                .Database
                .Migrate();
        
            logger.LogInformation("Database migration completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while migrating the database");
        
            throw;
        }
    }
}