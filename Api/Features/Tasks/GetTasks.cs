using System.Security.Claims;
using Api.Data.Enums;
using Api.Data.Models;
using FluentValidation;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Tasks;

public static class GetTasks
{
    [UsedImplicitly]
    public record Request(
        string? State,
        int? MinPriority,
        int? MaxPriority,
        bool? Overdue,
        string? SortBy,
        bool SortDescending = true,
        int Page = 1,
        int PageSize = 10);

    [UsedImplicitly]
    public record Response(
        List<TaskDto> Items,
        int Page,
        int PageSize,
        int TotalCount,
        int TotalPages,
        bool HasPrevious,
        bool HasNext);

    [UsedImplicitly]
    public record TaskDto(
        Guid Id,
        string Title,
        string Status,
        DateTime CreatedAt,
        DateTime? DueDate,
        int Priority,
        bool IsOverdue);

    [UsedImplicitly]
    public class Validator 
        : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Page)
                .GreaterThan(0)
                .WithMessage("Page must be greater than 0");
            
            RuleFor(x => x.PageSize)
                .InclusiveBetween(1, 100)
                .WithMessage("Page size must be between 1 and 100");

            RuleFor(x => x.MinPriority)
                .InclusiveBetween(1, 5)
                .When(x => x.MinPriority.HasValue)
                .WithMessage("MinPriority must be between 1 and 5");

            RuleFor(x => x.MaxPriority)
                .InclusiveBetween(1, 5)
                .When(x => x.MaxPriority.HasValue)
                .WithMessage("MaxPriority must be between 1 and 5");

            RuleFor(x => x)
                .Must(x => !x.MinPriority.HasValue || !x.MaxPriority.HasValue || x.MinPriority <= x.MaxPriority)
                .WithMessage("MinPriority cannot be greater than MaxPriority");

            RuleFor(x => x.SortBy)
                .Must(x => string.IsNullOrEmpty(x) || 
                           new[] { "title", "createdat", "duedate", "priority", "status" }.Contains(x.ToLower()))
                .WithMessage("SortBy must be one of: title, createdAt, dueDate, priority, status");
        }
    }

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("tasks", Handler)
                .WithTags("Tasks")
                .WithName("GetTasks")
                .WithSummary("Get user's tasks")
                .WithDescription("Returns paginated list of tasks for the authenticated user")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        [AsParameters] Request request,
        ApplicationDbContext dbContext,
        Validator validator,
        ClaimsPrincipal userPrincipal,
        ILogger<Endpoint> logger)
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

        try
        {
            var query = dbContext.Tasks
                .AsNoTracking()
                .Where(t => t.UserId == userId);
            
            if (!string.IsNullOrEmpty(request.State))
            {
                if (Enum.TryParse<TaskState>(request.State, true, out var state))
                {
                    query = query.Where(t => t.State == state);
                }
            }

            if (request.MinPriority.HasValue)
            {
                query = query.Where(t => t.Priority >= request.MinPriority.Value);
            }

            if (request.MaxPriority.HasValue)
            {
                query = query.Where(t => t.Priority <= request.MaxPriority.Value);
            }

            if (request.Overdue == true)
            {
                var now = DateTime.UtcNow;
                query = query.Where(t => t.DueDate.HasValue && t.DueDate < now && t.State != TaskState.Finished);
            }
            
            query = ApplySorting(query, request.SortBy, request.SortDescending);
            
            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

            var items = await query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(t => new TaskDto(
                    t.Id,
                    t.Title,
                    t.State.ToString(),
                    t.CreatedAt,
                    t.DueDate,
                    t.Priority,
                    t.DueDate.HasValue && t.DueDate < DateTime.UtcNow && t.State != TaskState.Finished
                ))
                .ToListAsync();
            
            var response = new Response(
                items,
                request.Page,
                request.PageSize,
                totalCount,
                totalPages,
                request.Page > 1,
                request.Page < totalPages
            );

            logger.LogDebug(
                "Retrieved {Count} tasks for user {UserId} (page {Page}/{TotalPages})", 
                items.Count, userId, request.Page, totalPages);

            return Results.Ok(response);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting tasks for user {UserId}", userId);
            return Results.Problem(
                title: "Internal Server Error",
                detail: "An error occurred while retrieving tasks",
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }

    private static IQueryable<TaskItem> ApplySorting(
        IQueryable<TaskItem> query, 
        string? sortBy, 
        bool descending)
    {
        if (string.IsNullOrEmpty(sortBy))
        {
            sortBy = "createdat";
        }

        var sortField = sortBy.ToLower();

        return (sortField, descending) switch
        {
            ("title", true) => query.OrderByDescending(t => t.Title),
            ("title", false) => query.OrderBy(t => t.Title),
            
            ("createdat", true) => query.OrderByDescending(t => t.CreatedAt),
            ("createdat", false) => query.OrderBy(t => t.CreatedAt),
            
            ("duedate", true) => query.OrderByDescending(t => t.DueDate),
            ("duedate", false) => query.OrderBy(t => t.DueDate),
            
            ("priority", true) => query.OrderByDescending(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            ("priority", false) => query.OrderBy(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            
            ("status", true) => query.OrderByDescending(t => t.State).ThenByDescending(t => t.CreatedAt),
            ("status", false) => query.OrderBy(t => t.State).ThenByDescending(t => t.CreatedAt),
            
            _ => query.OrderByDescending(t => t.CreatedAt)
        };
    }
}