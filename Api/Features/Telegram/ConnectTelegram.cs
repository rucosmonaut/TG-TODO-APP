using System.Security.Claims;
using Api.Data.Models;
using Contracts.Events;
using FluentValidation;
using JetBrains.Annotations;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Telegram;

public static class ConnectTelegram
{
    [UsedImplicitly]
    public record Request(
        long ChatId);

    [UsedImplicitly]
    public record Response(
        bool Success,
        string Message,
        DateTime ConnectedAt);

    [UsedImplicitly]
    public class Validator 
        : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.ChatId)
                .GreaterThan(0)
                .WithMessage("Invalid ChatId");
        }
    }

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("telegram/connect", Handler)
                .WithTags("Telegram")
                .WithName("ConnectTelegram")
                .WithSummary("Connect Telegram chat to user account")
                .WithDescription("Links a Telegram chat to the authenticated user")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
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
                title: "Validation Error");
        }
        
        var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Results.Unauthorized();
        }
        
        var user = await dbContext
            .ApplicationUsers
            .Include(u => u.TelegramConnection)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return Results.NotFound(new { error = "User not found" });
        }
        
        var existingConnection = await dbContext.TelegramUsers
            .FirstOrDefaultAsync(t => t.ChatId == request.ChatId);

        if (existingConnection != null && existingConnection.UserId != userId)
        {
            logger.LogWarning(
                "ChatId {ChatId} is already connected to another user", 
                request.ChatId);
            
            return Results.Conflict(new 
            { 
                error = "This Telegram chat is already connected to another account" 
            });
        }
        
        if (user.TelegramConnection != null)
        {
            user.TelegramConnection.ChatId = request.ChatId;
            user.TelegramConnection.ConnectedAt = DateTime.UtcNow;
            user.TelegramConnection.IsActive = true;
            
            logger.LogInformation(
                "Updated Telegram connection for user {UserId}", 
                userId);
        }
        else
        {
            var telegramUser = new TelegramUser
            {
                Id = Guid.NewGuid(),
                ChatId = request.ChatId,
                UserId = userId,
                ConnectedAt = DateTime.UtcNow,
                IsActive = true
            };
            
            await dbContext.TelegramUsers.AddAsync(telegramUser);
            
            logger.LogInformation(
                "Created Telegram connection for user {UserId}", 
                userId);
        }

        await dbContext.SaveChangesAsync();

        await publishEndpoint.Publish(new TelegramConnectedEvent
        {
            UserId = userId,
            ChatId = request.ChatId,
            Username = user.Username,
            ConnectedAt = DateTime.UtcNow
        });
        
        return Results.Ok(new Response(
            true,
            "Telegram connected successfully",
            DateTime.UtcNow
        ));
    }
}