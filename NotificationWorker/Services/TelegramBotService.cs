using Contracts.Events;
using NotificationWorker.Services.Abstractions;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace NotificationWorker.Services;

public class TelegramBotService(
    ITelegramBotClient botClient,
    ILogger<TelegramBotService> logger)
    : ITelegramBotService
{
    public async Task<bool> SendTextMessageAsync(
        long chatId, 
        string text, 
        ReplyMarkup? replyMarkup = null)
    {
        try
        {
            var message = await botClient.SendMessage(
                chatId: chatId,
                text: text,
                parseMode: ParseMode.Markdown,
                replyMarkup: replyMarkup);

            logger.LogDebug(
                "Message sent to chat {ChatId}. MessageId: {MessageId}", 
                chatId, message.MessageId);
            
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send message to chat {ChatId}", chatId);
            return false;
        }
    }

    public async Task<bool> SendTaskCreatedNotificationAsync(
        long chatId, 
        TaskCreatedEvent taskEvent)
    {
        var message = taskEvent.GetNotificationMessage();
        
        var keyboard = new InlineKeyboardMarkup([
            [
                InlineKeyboardButton.WithCallbackData(
                    text: "👀 Посмотреть", 
                    callbackData: $"view_{taskEvent.TaskId}")
            ]
        ]);

        return await SendTextMessageAsync(
            chatId: chatId, 
            text: message, 
            replyMarkup: keyboard);
    }

    public async Task<bool> SendTaskStatusChangedNotificationAsync(
        long chatId, 
        TaskStatusChangedEvent taskEvent)
    {
        var message = taskEvent.GetNotificationMessage();
        
        var keyboard = new InlineKeyboardMarkup([
            [
                InlineKeyboardButton.WithCallbackData(
                    text: "👀 Посмотреть", 
                    callbackData: $"view_{taskEvent.TaskId}")
            ]
        ]);

        return await SendTextMessageAsync(
            chatId: chatId, 
            text: message, 
            replyMarkup: keyboard);
    }

    public async Task<bool> SendTaskUpdatedNotificationAsync(
        long chatId, 
        TaskUpdatedEvent taskEvent)
    {
        var message = taskEvent.GetNotificationMessage();
        
        return await SendTextMessageAsync(
            chatId: chatId, 
            text: message);
    }

    public async Task<bool> SendTaskDeletedNotificationAsync(
        long chatId, 
        TaskDeletedEvent taskEvent)
    {
        var message = taskEvent.GetNotificationMessage();
        
        return await SendTextMessageAsync(
            chatId: chatId, 
            text: message);
    }

    public async Task<bool> SendWelcomeMessageAsync(
        long chatId, 
        string? username)
    {
        var message = $"👋 *Добро пожаловать, {username ?? "пользователь"}!*\n\n" +
                      "Я буду присылать уведомления о задачах из Todo API.\n\n" +
                      "Чтобы начать получать уведомления:\n" +
                      "1. Зарегистрируйся в Todo API\n" +
                      "2. Войди в систему\n" +
                      "3. Подключи Telegram через API\n\n" +
                      "Команды:\n" +
                      "/start - показать это сообщение\n" +
                      "/help - помощь\n" +
                      "/status - проверить подключение";

        return await SendTextMessageAsync(
            chatId: chatId, 
            text: message);
    }
}