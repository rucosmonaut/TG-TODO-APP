namespace Contracts.Events;

public record TaskStatusChangedEvent
{
    public Guid TaskId { get; init; }
    
    public string TaskTitle { get; init; } = string.Empty;
    
    public string OldStatus { get; init; } = string.Empty;
    
    public string NewStatus { get; init; } = string.Empty;
    
    public DateTime ChangedAt { get; init; }
    
    public string ChangedBy { get; init; } = string.Empty;
    
    public Guid UserId { get; init; }
    
    public string GetStatusEmoji() => NewStatus switch
    {
        "New" => "🆕",
        "InProgress" => "⚙️",
        "Finished" => "✅",
        _ => "📌"
    };
    
    public string GetNotificationMessage()
    {
        var emoji = GetStatusEmoji();
        
        return $"{emoji} *Статус задачи изменен*\n\n" +
               $"*{TaskTitle}*\n\n" +
               $"Из *{OldStatus}* → *{NewStatus}*\n" +
               $"🕐 {ChangedAt:HH:mm dd.MM.yyyy}\n" +
               $"👤 Кем: {ChangedBy}";
    }
}