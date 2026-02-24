using System.Security.Claims;
using Api.Data.Enums;
using Api.Data.Models;
using Contracts.Events;
using FluentValidation;
using JetBrains.Annotations;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Tasks;

public static class UpdateTaskStatus
{
    [UsedImplicitly]
    public record Request(string Status);

    [UsedImplicitly]
    private class Response(
        Guid Id,
        string Status,
        DateTime? UpdatedAt,
        string Message);

    [UsedImplicitly]
    public class Validator 
        : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Status)
                .NotEmpty()
                .WithMessage("Status is required")
                .Must(status => Enum.TryParse<TaskState>(status, true, out _))
                .WithMessage("Invalid status value. Allowed values: New, InProgress, Finished");
        }
    }

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPatch("tasks/{id:guid}/status", Handler)
                .WithTags("Tasks")
                .WithName("UpdateTaskStatus")
                .WithSummary("Update task status")
                .WithDescription("Updates the status of a specific task")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        Guid id,
        Request request,
        ApplicationDbContext dbContext,
        Validator validator,
        ClaimsPrincipal userPrincipal,
        ILogger<Endpoint> logger,
        IPublishEndpoint publishEndpoint)
    {
        var validationResult = await validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(
                validationResult.ToDictionary(),
                title: "Validation Error",
                statusCode: StatusCodes.Status400BadRequest);
        }
        
        var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Results.Unauthorized();
        }
        
        var task = await dbContext
            .Tasks
            .Include(taskItem => taskItem.ApplicationUser)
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
        
        var oldStatus = task.State;
        var newStatus = Enum.Parse<TaskState>(request.Status, true);

        if (task.State == newStatus)
        {
            return Results.Ok(
                value: new Response(
                    Id: task.Id,
                    Status: task.State.ToString(),
                    UpdatedAt: task.UpdatedAt,
                    Message: "Status unchanged"
                ));
        }
        
        if (!IsValidTransition(oldStatus, newStatus))
        {
            return Results.Problem(
                title: "Invalid Status Transition",
                detail: $"Cannot change status from {oldStatus} to {newStatus}",
                statusCode: StatusCodes.Status400BadRequest);
        }

        task.UpdateStatus(newStatus);
        await dbContext.SaveChangesAsync();

        await publishEndpoint.Publish(
            message: new TaskStatusChangedEvent
            {
                TaskId = task.Id,
                TaskTitle = task.Title,
                OldStatus = oldStatus.ToString(),
                NewStatus = newStatus.ToString(),
                ChangedAt = DateTime.UtcNow,
                ChangedBy = task.ApplicationUser?.Username ?? "System",
                UserId = userId
            });
        
        logger.LogInformation(
            "Task {TaskId} status changed: {OldStatus} -> {NewStatus} by user {UserId}",
            task.Id, oldStatus, newStatus, userId);

        return Results.Ok(new Response(
            task.Id,
            task.State.ToString(),
            task.UpdatedAt,
            "Status updated successfully"
        ));
    }

    private static bool IsValidTransition(
        TaskState oldState, 
        TaskState newState)
    {
        return (oldStatus: oldState, newStatus: newState) switch
        {
            (TaskState.New, TaskState.InProgress) => true,
            (TaskState.New, TaskState.Finished) => true,
            
            (TaskState.InProgress, TaskState.Finished) => true,
            (TaskState.InProgress, TaskState.New) => true,
            
            (TaskState.Finished, _) => false,
            
            _ => false
        };
    }
}