using NotificationWorker.Data.Models;

namespace NotificationWorker.Repositories.Abstractions;

public interface IUserConnectionRepository
{
    Task<UserConnection?> GetByUserIdAsync(
        Guid userId);
    
    Task<UserConnection?> GetByChatIdAsync(
        long chatId);
    
    Task<bool> AddOrUpdateAsync(
        UserConnection connection);
}