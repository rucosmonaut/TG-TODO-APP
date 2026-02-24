using Contracts.Events;
using JetBrains.Annotations;
using MassTransit;
using NotificationWorker.Repositories.Abstractions;
using NotificationWorker.Services.Abstractions;

namespace NotificationWorker.Consumers;

[UsedImplicitly]
public class TaskStatusChangedConsumer(
    IUserConnectionRepository connectionRepository,
    ITelegramBotService telegramBot,
    ILogger<TaskStatusChangedConsumer> logger)
    : IConsumer<TaskStatusChangedEvent>
{
    public async Task Consume(ConsumeContext<TaskStatusChangedEvent> context)
    {
        var taskEvent = context.Message;
        
        logger.LogInformation(
            "Processing TaskStatusChanged event for task {TaskId}", 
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

            var success = await telegramBot.SendTaskStatusChangedNotificationAsync(
                connection.ChatId, 
                taskEvent);

            if (success)
            {
                logger.LogInformation(
                    "Task status changed notification sent to user {UserId}", 
                    taskEvent.UserId);
            }
            else
            {
                logger.LogError(
                    "Failed to send task status changed notification to user {UserId}", 
                    taskEvent.UserId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, 
                "Error processing TaskStatusChanged event for task {TaskId}", 
                taskEvent.TaskId);
            throw;
        }
    }
}