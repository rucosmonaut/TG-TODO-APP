using System.Security.Claims;
using Api.Data.Models;
using JetBrains.Annotations;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Telegram;

public static class GetTelegramStatus
{
    [UsedImplicitly]
    public record Response(
        bool IsConnected,
        long? ChatId,
        DateTime? ConnectedAt);

    [UsedImplicitly]
    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("telegram/status", Handler)
                .WithTags("Telegram")
                .WithName("GetTelegramStatus")
                .WithSummary("Get Telegram connection status")
                .WithDescription("Returns the Telegram connection status for the authenticated user")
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
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.UserId == userId);

        if (telegramUser == null)
        {
            return Results.Ok(new Response(
                false,
                null,
                null
            ));
        }

        return Results.Ok(new Response(
            true,
            telegramUser.ChatId,
            telegramUser.ConnectedAt
        ));
    }
}