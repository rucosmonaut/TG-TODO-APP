namespace NotificationWorker.Data.Models;

public class UserConnection
{
    public Guid UserId { get; init; }
    
    public long ChatId { get; set; }
    
    public string? Username { get; set; }
    
    public DateTime ConnectedAt { get; set; }
    
    public bool IsActive { get; set; } = true;
}