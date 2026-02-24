namespace Contracts.Events;

public record TaskCreatedEvent
{
    public Guid TaskId { get; init; }
    
    public string Title { get; init; } = string.Empty;
    
    public string Description { get; init; } = string.Empty;
    
    public string State { get; init; } = string.Empty;
    
    public DateTime CreatedAt { get; init; }
    
    public DateTime? DueDate { get; init; }
    
    public int Priority { get; init; }
    
    public Guid UserId { get; init; }
    
    public string UserName { get; init; } = string.Empty;
    
    public string GetNotificationMessage()
    {
        var priorityEmoji = Priority switch
        {
            5 => "🔴",
            4 => "🟠",
            3 => "🟡",
            2 => "🔵",
            _ => "⚪"
        };

        return $"📝 *Новая задача*\n\n" +
               $"*{Title}*\n" +
               $"{Description}\n\n" +
               $"{priorityEmoji} Приоритет: {Priority}\n" +
               $"📅 Создана: {CreatedAt:dd.MM.yyyy HH:mm}\n" +
               $"👤 Автор: {UserName}";
    }
}