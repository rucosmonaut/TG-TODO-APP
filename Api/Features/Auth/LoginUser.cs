using Api.Data.Models;
using Api.Services.Abstractions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Auth;

public static class Login
{
    public record Request(
        string Username, 
        string Password);
    
    public record Response(
        string Token,
        string Username,
        DateTime ExpiresAt);

    public class Validator 
        : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Username).NotEmpty();
            RuleFor(x => x.Password).NotEmpty();
        }
    }

    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(
            IEndpointRouteBuilder app)
        {
            app.MapPost("auth/login", Handler)
                .WithTags("Auth")
                .WithName("Login")
                .AllowAnonymous();
        }
    }

    public static async Task<IResult> Handler(
        Request request,
        ApplicationDbContext dbContext,
        IPasswordService passwordService,
        IJwtService jwtService,
        Validator validator,
        ILogger<Endpoint> logger)
    {
        var validationResult = await validator.ValidateAsync(request);
        
        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }
        
        var user = await dbContext
            .ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == request.Username 
                                      || u.Email == request.Username);

        if (user == null)
        {
            return Results.Unauthorized();
        }
        
        if (!passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            logger.LogWarning("Failed login attempt for {Username}", request.Username);
            return Results.Unauthorized();
        }
        
        var token = jwtService.GenerateToken(user);

        logger.LogInformation("User logged in: {Username}", user.Username);

        return Results.Ok(
            value: new Response(
            Token: token,
            Username: user.Username,
            ExpiresAt: DateTime.UtcNow.AddHours(1)
        ));
    }
}