using Api.Data.Enums;

namespace Api.Data.Models;

public class TaskItem
{
    public Guid Id { get; set; }
    
    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
    
    public TaskState State { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? UpdatedAt { get; set; }
    
    public DateTime? DueDate { get; set; }
    
    public int Priority { get; set; }
    
    public Guid UserId { get; set; }
    
    public void UpdateStatus(
        TaskState newState)
    {
        if (State == newState) return;
        
        State = newState;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public ApplicationUser? ApplicationUser { get; set; }
}