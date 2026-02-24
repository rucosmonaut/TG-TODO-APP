namespace Contracts.Events;

public record TelegramConnectedEvent
{
    public Guid UserId { get; init; }
    
    public long ChatId { get; init; }
    
    public string? Username { get; init; }
    
    public DateTime ConnectedAt { get; init; }
    
    public string GetNotificationMessage()
    {
        return $"✅ *Telegram подключен*\n\n" +
               $"Аккаунт @{Username} успешно подключен!\n" +
               $"Теперь вы будете получать уведомления о задачах.";
    }
}