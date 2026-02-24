using Contracts.Events;
using JetBrains.Annotations;
using MassTransit;
using NotificationWorker.Data.Models;
using NotificationWorker.Repositories.Abstractions;
using NotificationWorker.Services.Abstractions;

namespace NotificationWorker.Consumers;

[UsedImplicitly]
public class TelegramConnectedConsumer(
    IUserConnectionRepository connectionRepository,
    ITelegramBotService telegramBot,
    ILogger<TelegramConnectedConsumer> logger)
    : IConsumer<TelegramConnectedEvent>
{
    public async Task Consume(ConsumeContext<TelegramConnectedEvent> context)
    {
        var connectionEvent = context.Message;
        
        logger.LogInformation(
            "Processing TelegramConnected event for user {UserId}", 
            connectionEvent.UserId);

        try
        {
            var connection = new UserConnection
            {
                UserId = connectionEvent.UserId,
                ChatId = connectionEvent.ChatId,
                Username = connectionEvent.Username,
                ConnectedAt = connectionEvent.ConnectedAt,
                IsActive = true
            };

            await connectionRepository.AddOrUpdateAsync(connection);
            
            var success = await telegramBot.SendWelcomeMessageAsync(
                connectionEvent.ChatId, 
                connectionEvent.Username);

            if (success)
            {
                logger.LogInformation(
                    "Welcome message sent to user {UserId} (chat {ChatId})", 
                    connectionEvent.UserId, connectionEvent.ChatId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, 
                "Error processing TelegramConnected event for user {UserId}", 
                connectionEvent.UserId);
            throw;
        }
    }
}