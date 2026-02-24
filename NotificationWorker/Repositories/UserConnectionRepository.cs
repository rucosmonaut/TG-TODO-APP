using Microsoft.EntityFrameworkCore;
using NotificationWorker.Data.Models;
using NotificationWorker.Repositories.Abstractions;

namespace NotificationWorker.Repositories;

public class UserConnectionRepository(
    ApplicationDbContext dbContext,
    ILogger<UserConnectionRepository> logger)
    : IUserConnectionRepository
{
    public async Task<UserConnection?> GetByUserIdAsync(
        Guid userId)
    {
        return await dbContext
            .UserConnections
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.UserId == userId 
                                      && c.IsActive);
    }

    public async Task<UserConnection?> GetByChatIdAsync(
        long chatId)
    {
        return await dbContext
            .UserConnections
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ChatId == chatId 
                                      && c.IsActive);
    }

    public async Task<bool> AddOrUpdateAsync(
        UserConnection connection)
    {
        var existing = await dbContext
            .UserConnections
            .FirstOrDefaultAsync(c => c.UserId 
                                      == connection.UserId);

        if (existing == null)
        {
            await dbContext
                .UserConnections
                .AddAsync(connection);
            
            logger.LogDebug("Added connection for user {UserId}", connection.UserId);
        }
        else
        {
            existing.ChatId = connection.ChatId;
            existing.Username = connection.Username;
            existing.ConnectedAt = connection.ConnectedAt;
            existing.IsActive = connection.IsActive;

            logger.LogDebug("Updated connection for user {UserId}", connection.UserId);
        }

        var saved = await dbContext.SaveChangesAsync() > 0;
        return saved;
    }
}