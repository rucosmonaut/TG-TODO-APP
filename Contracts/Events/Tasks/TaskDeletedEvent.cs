namespace Contracts.Events;

public record TaskDeletedEvent
{
    public Guid TaskId { get; init; }
    
    public string TaskTitle { get; init; } = string.Empty;
    
    public DateTime DeletedAt { get; init; }
    
    public Guid UserId { get; init; }
    
    public string GetNotificationMessage()
    {
        return $"🗑️ *Задача удалена*\n\n" +
               $"*{TaskTitle}*\n" +
               $"🕐 {DeletedAt:HH:mm dd.MM.yyyy}";
    }
}