using System.Security.Claims;
using Api.Data.Models;
using Contracts.Events;
using FluentValidation;
using JetBrains.Annotations;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Tasks;

public static class UpdateTask
{
    [UsedImplicitly]
    public record Request(
        string Title,
        string Description,
        DateTime? DueDate,
        int Priority);

    [UsedImplicitly]
    public record Response(
        Guid Id,
        string Title,
        string Description,
        string Status,
        DateTime? DueDate,
        int Priority,
        DateTime? UpdatedAt);

    [UsedImplicitly]
    public class Validator 
        : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Title)
                .NotEmpty()
                .WithMessage("Title is required")
                .MaximumLength(200)
                .WithMessage("Title must not exceed 200 characters");
            
            RuleFor(x => x.Description)
                .MaximumLength(1000)
                .WithMessage("Description must not exceed 1000 characters");
            
            RuleFor(x => x.Priority)
                .InclusiveBetween(1, 5)
                .WithMessage("Priority must be between 1 and 5");
            
            RuleFor(x => x.DueDate)
                .GreaterThanOrEqualTo(DateTime.Today)
                .WithMessage("Due date cannot be in the past")
                .When(x => x.DueDate.HasValue);
        }
    }

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("tasks/{id:guid}", Handler)
                .WithTags("Tasks")
                .WithName("UpdateTask")
                .WithSummary("Update task completely")
                .WithDescription("Updates all fields of a specific task")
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
        
        task.Title = request.Title.Trim();
        task.Description = request.Description.Trim();
        task.DueDate = request.DueDate?.ToUniversalTime();
        task.Priority = request.Priority;
        task.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync();

        await publishEndpoint.Publish(
            message: new TaskUpdatedEvent
            {
                TaskId = task.Id,
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Priority = task.Priority,
                UpdatedAt = task.UpdatedAt.Value,
                UserId = userId
            });
        
        logger.LogInformation(
            "Task {TaskId} updated by user {UserId}", 
            task.Id, userId);
        
        var response = new Response(
            task.Id,
            task.Title,
            task.Description,
            task.State.ToString(),
            task.DueDate,
            task.Priority,
            task.UpdatedAt
        );

        return Results.Ok(response);
    }
}