using Contracts.Events;
using Telegram.Bot.Types.ReplyMarkups;

namespace NotificationWorker.Services.Abstractions;

public interface ITelegramBotService
{
    Task<bool> SendTextMessageAsync(
        long chatId, 
        string text, 
        ReplyMarkup? replyMarkup = null);
    
    Task<bool> SendTaskCreatedNotificationAsync(
        long chatId, 
        TaskCreatedEvent taskEvent);
    
    Task<bool> SendTaskStatusChangedNotificationAsync(
        long chatId, 
        TaskStatusChangedEvent taskEvent);
    
    Task<bool> SendTaskUpdatedNotificationAsync(
        long chatId, 
        TaskUpdatedEvent taskEvent);
    
    Task<bool> SendTaskDeletedNotificationAsync(
        long chatId, 
        TaskDeletedEvent taskEvent);
    
    Task<bool> SendWelcomeMessageAsync(
        long chatId, 
        string? username);
}