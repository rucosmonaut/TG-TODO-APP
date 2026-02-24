namespace Api.Data.Models;

public class ConnectionToken
{
    public Guid Id { get; set; }
    
    public string Token { get; set; } = string.Empty;
    
    public Guid UserId { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime ExpiresAt { get; set; }
    
    public bool IsUsed { get; set; }
    
    public DateTime? UsedAt { get; set; }
    
    public long? UsedByChatId { get; set; }

    public ApplicationUser? User { get; set; }
}