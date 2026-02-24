namespace Api.Data.Models;

public class TelegramUser
{
    public Guid Id { get; set; }
    
    public long ChatId { get; set; }
    
    public Guid UserId { get; set; }
    
    public DateTime ConnectedAt { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    public ApplicationUser? ApplicationUser { get; set; }
}