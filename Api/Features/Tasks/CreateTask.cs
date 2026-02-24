using System.Security.Claims;
using Api.Data.Models;
using Contracts.Events;
using FluentValidation;
using JetBrains.Annotations;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Tasks;

public static class CreateTask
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
        string Status,
        DateTime CreatedAt,
        DateTime? DueDate,
        int Priority);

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
            app.MapPost("tasks", Handler)
                .WithTags("Tasks")
                .WithName("CreateTask")
                .WithSummary("Create a new task")
                .WithDescription("Creates a new task for the authenticated user")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        Request request,
        ApplicationDbContext dbContext,
        Validator validator,
        ILogger<Endpoint> logger,
        ClaimsPrincipal userPrincipal,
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
        
        var user = await dbContext
            .ApplicationUsers
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return Results.Problem(
                title: "User not found",
                detail: "The authenticated user does not exist",
                statusCode: StatusCodes.Status401Unauthorized);
        }
        
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            State = Data.Enums.TaskState.New,
            CreatedAt = DateTime.UtcNow,
            DueDate = request.DueDate?.ToUniversalTime(),
            Priority = request.Priority,
            UserId = userId
        };

        await dbContext.Tasks.AddAsync(task);
        await dbContext.SaveChangesAsync();

        await publishEndpoint.Publish(
            message: new TaskCreatedEvent
            {
                TaskId = task.Id,
                Title = task.Title,
                Description = task.Description,
                State = task.State.ToString(),
                CreatedAt = task.CreatedAt,
                DueDate = task.DueDate,
                Priority = task.Priority,
                UserId = userId,
                UserName = user.Username
            });
        
        logger.LogInformation(
            "Task created: {TaskId} - {Title} by user {UserId}", 
            task.Id, task.Title, userId);
        
        var response = new Response(
            task.Id,
            task.Title,
            task.State.ToString(),
            task.CreatedAt,
            task.DueDate,
            task.Priority
        );

        return Results.Created($"/tasks/{response.Id}", response);
    }
}