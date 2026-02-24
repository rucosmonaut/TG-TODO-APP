using Contracts.Events;
using JetBrains.Annotations;
using MassTransit;
using NotificationWorker.Repositories.Abstractions;
using NotificationWorker.Services.Abstractions;

namespace NotificationWorker.Consumers;

[UsedImplicitly]
public class TaskCreatedConsumer(
    IUserConnectionRepository connectionRepository,
    ITelegramBotService telegramBotService,
    ILogger<TaskCreatedConsumer> logger)
    : IConsumer<TaskCreatedEvent>
{
    public async Task Consume(
        ConsumeContext<TaskCreatedEvent> context)
    {
        var taskEvent = context.Message;
        
        logger.LogInformation(
            "📥 Received TaskCreated event for task {TaskId} by user {UserId}", 
            taskEvent.TaskId, taskEvent.UserId);

        try
        {
            var connection = await connectionRepository.GetByUserIdAsync(taskEvent.UserId);
            
            if (connection == null || !connection.IsActive)
            {
                logger.LogWarning(
                    message: "⚠️ User {UserId} has no active Telegram connection", 
                    args: taskEvent.UserId);
                return;
            }
            
            var success = await telegramBotService.SendTaskCreatedNotificationAsync(
                chatId: connection.ChatId, 
                taskEvent: taskEvent);

            if (success)
            {
                logger.LogInformation(
                    message: "✅ Task created notification sent to user {UserId} (chat: {ChatId})", 
                    taskEvent.UserId, connection.ChatId);
            }
            else
            {
                logger.LogError(
                    message: "❌ Failed to send task created notification to user {UserId}", 
                    args: taskEvent.UserId);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, 
                message: "💥 Error processing TaskCreated event for task {TaskId}", 
                args: taskEvent.TaskId);
            throw;
        }
    }
}