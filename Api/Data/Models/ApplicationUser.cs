namespace Api.Data.Models;

public class ApplicationUser
{
    public Guid Id { get; set; }

    public string Username { get; set; } = string.Empty;
    
    public string Email { get; set; } = string.Empty;
    
    public string PasswordHash { get; set; } = string.Empty;
    
    public string? TelegramUsername { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public TelegramUser? TelegramConnection { get; set; }
    
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}