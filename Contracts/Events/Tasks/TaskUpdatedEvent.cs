namespace Contracts.Events;

public record TaskUpdatedEvent
{
    public Guid TaskId { get; init; }
    
    public string Title { get; init; } = string.Empty;
    
    public string Description { get; init; } = string.Empty;
    
    public DateTime? DueDate { get; init; }
    
    public int Priority { get; init; }
    
    public DateTime UpdatedAt { get; init; }
    
    public Guid UserId { get; init; }
    
    public string GetNotificationMessage()
    {
        return $"✏️ *Задача обновлена*\n\n" +
               $"*{Title}*\n" +
               $"📅 Новый срок: {DueDate:dd.MM.yyyy}\n" +
               $"📊 Приоритет: {Priority}\n" +
               $"🕐 {UpdatedAt:HH:mm dd.MM.yyyy}";
    }
}