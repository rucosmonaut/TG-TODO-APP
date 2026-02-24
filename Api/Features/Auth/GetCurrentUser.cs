using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;
using System.Security.Claims;
using Api.Data.Models;

namespace Api.Features.Auth;

public static class GetCurrentUser
{
    public record Response(
        Guid Id,
        string Username,
        string Email,
        string? TelegramUsername);

    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(
            IEndpointRouteBuilder app)
        {
            app.MapGet("auth/me", Handler)
                .WithTags("Auth")
                .WithName("GetCurrentUser")
                .RequireAuthorization();
        }
    }

    public static async Task<IResult> Handler(
        ClaimsPrincipal userPrincipal,
        ApplicationDbContext dbContext)
    {
        var userIdClaim = userPrincipal.FindFirst(ClaimTypes.NameIdentifier);
        
        if (userIdClaim == null 
            || !Guid.TryParse(userIdClaim.Value, out var userId))
        {
            return Results.Unauthorized();
        }

        var user = await dbContext
            .ApplicationUsers
            .Where(u => u.Id == userId)
            .Select(u => new Response(u.Id, u.Username, u.Email, u.TelegramUsername))
            .FirstOrDefaultAsync();

        if (user == null)
        {
            return Results.NotFound();
        }

        return Results.Ok(user);
    }
}