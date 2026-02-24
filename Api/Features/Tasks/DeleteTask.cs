using System.Security.Claims;
using Api.Data.Models;
using Contracts.Events;
using JetBrains.Annotations;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Tasks;

public static class DeleteTask
{
    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("tasks/{id:guid}", Handler)
                .WithTags("Tasks")
                .WithName("DeleteTask")
                .WithSummary("Delete task")
                .WithDescription("Deletes a specific task")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        Guid id,
        ApplicationDbContext dbContext,
        ClaimsPrincipal userPrincipal,
        ILogger<Endpoint> logger,
        IPublishEndpoint publishEndpoint)
    {
        var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Results.Unauthorized();
        }
        
        var task = await dbContext.Tasks
            .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

        if (task == null)
        {
            logger.LogWarning(
                "Task {TaskId} not found or does not belong to user {UserId}", 
                id, userId);
            
            return Results.Problem(
                title: "Not Found",
                detail: $"Task with ID {id} not found",
                statusCode: StatusCodes.Status404NotFound);
        }

        var taskTitle = task.Title;
        
        var taskId = task.Id;
        
        dbContext.Tasks.Remove(task);
        await dbContext.SaveChangesAsync();

        await publishEndpoint.Publish(new TaskDeletedEvent
        {
            TaskId = taskId,
            TaskTitle = taskTitle,
            DeletedAt = DateTime.UtcNow,
            UserId = userId
        });
        
        logger.LogInformation("Task {TaskId} deleted by user {UserId}", id, userId);

        return Results.NoContent();
    }
}