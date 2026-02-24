using System.Security.Claims;
using Api.Data.Models;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Telegram;

public static class DisconnectTelegram
{
    [UsedImplicitly]
    public record Response(
        bool Success,
        string Message);

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("telegram/disconnect", Handler)
                .WithTags("Telegram")
                .WithName("DisconnectTelegram")
                .WithSummary("Disconnect Telegram from user account")
                .WithDescription("Removes the Telegram connection for the authenticated user")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        ApplicationDbContext dbContext,
        ClaimsPrincipal userPrincipal,
        ILogger<Endpoint> logger)
    {
        var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier);
        if (userIdClaim == null || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Results.Unauthorized();
        }
        
        var telegramUser = await dbContext.TelegramUsers
            .FirstOrDefaultAsync(t => t.UserId == userId);

        if (telegramUser == null)
        {
            return Results.Ok(new Response(
                true,
                "No Telegram connection found"
            ));
        }
        
        dbContext.TelegramUsers.Remove(telegramUser);
        await dbContext.SaveChangesAsync();

        logger.LogInformation(
            "Telegram disconnected for user {UserId}", 
            userId);

        return Results.Ok(new Response(
            true,
            "Telegram disconnected successfully"
        ));
    }
}