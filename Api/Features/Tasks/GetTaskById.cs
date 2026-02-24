using System.Security.Claims;
using Api.Data.Enums;
using Api.Data.Models;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Tasks;

public static class GetTaskById
{
    [UsedImplicitly]
    public record Response(
        Guid Id,
        string Title,
        string Description,
        string Status,
        DateTime CreatedAt,
        DateTime? UpdatedAt,
        DateTime? DueDate,
        int Priority,
        bool IsOverdue);

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("tasks/{id:guid}", Handler)
                .WithTags("Tasks")
                .WithName("GetTaskById")
                .WithSummary("Get task by ID")
                .WithDescription("Returns a specific task if it belongs to the authenticated user")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        Guid id,
        ApplicationDbContext dbContext,
        ClaimsPrincipal userPrincipal,
        ILogger<Endpoint> logger)
    {
        var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Results.Unauthorized();
        }
        
        var task = await dbContext.Tasks
            .AsNoTracking()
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
        
        var response = new Response(
            task.Id,
            task.Title,
            task.Description,
            task.State.ToString(),
            task.CreatedAt,
            task.UpdatedAt,
            task.DueDate,
            task.Priority,
            task.DueDate.HasValue && task.DueDate < DateTime.UtcNow && task.State != TaskState.Finished
        );

        logger.LogDebug("Retrieved task {TaskId} for user {UserId}", id, userId);

        return Results.Ok(response);
    }
}