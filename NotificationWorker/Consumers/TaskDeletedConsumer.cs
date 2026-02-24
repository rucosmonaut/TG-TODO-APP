using Contracts.Events;
using JetBrains.Annotations;
using MassTransit;
using NotificationWorker.Repositories.Abstractions;
using NotificationWorker.Services.Abstractions;

namespace NotificationWorker.Consumers;

[UsedImplicitly]
public class TaskDeletedConsumer(
    IUserConnectionRepository connectionRepository,
    ITelegramBotService telegramBot,
    ILogger<TaskDeletedConsumer> logger) 
    : IConsumer<TaskDeletedEvent>
{
    public async Task Consume(ConsumeContext<TaskDeletedEvent> context)
    {
        var taskEvent = context.Message;
        
        logger.LogInformation(
            "Processing TaskDeleted event for task {TaskId}", 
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

            var success = await telegramBot.SendTaskDeletedNotificationAsync(
                connection.ChatId, 
                taskEvent);

            if (success)
            {
                logger.LogInformation(
                    "Task deleted notification sent to user {UserId}", 
                    taskEvent.UserId);
            }
            else
            {
                logger.LogError(
                    "Failed to send task deleted notification to user {UserId}", 
                    taskEvent.UserId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, 
                "Error processing TaskDeleted event for task {TaskId}", 
                taskEvent.TaskId);
            throw;
        }
    }
}