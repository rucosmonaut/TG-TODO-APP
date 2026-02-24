using Contracts.Events;
using JetBrains.Annotations;
using MassTransit;
using NotificationWorker.Repositories.Abstractions;
using NotificationWorker.Services.Abstractions;

namespace NotificationWorker.Consumers;

[UsedImplicitly]
public class TaskUpdatedConsumer(
    IUserConnectionRepository connectionRepository,
    ITelegramBotService telegramBot,
    ILogger<TaskUpdatedConsumer> logger)
    : IConsumer<TaskUpdatedEvent>
{
    public async Task Consume(ConsumeContext<TaskUpdatedEvent> context)
    {
        var taskEvent = context.Message;
        
        logger.LogInformation(
            "Processing TaskUpdated event for task {TaskId}", 
            taskEvent.TaskId);

        try
        {
            var connection = await connectionRepository.GetByUserIdAsync(taskEvent.UserId);
            
            if (connection == null || !connection.IsActive)
            {
                logger.LogWarning(
                    "User {UserId} has no active Telegram connection", 
                    taskEvent.UserId);
                return;
            }

            var success = await telegramBot.SendTaskUpdatedNotificationAsync(
                connection.ChatId, 
                taskEvent);

            if (success)
            {
                logger.LogInformation(
                    "Task updated notification sent to user {UserId}", 
                    taskEvent.UserId);
            }
            else
            {
                logger.LogError(
                    "Failed to send task updated notification to user {UserId}", 
                    taskEvent.UserId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, 
                "Error processing TaskUpdated event for task {TaskId}", 
                taskEvent.TaskId);
            throw;
        }
    }
}