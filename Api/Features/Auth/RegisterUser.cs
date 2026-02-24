using Api.Data.Models;
using Api.Services.Abstractions;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Shared.Endpoints;

namespace Api.Features.Auth;

public static class RegisterUser
{
    public record Request(
        string Username,
        string Email,
        string Password,
        string? TelegramUsername);

    public record Response(
        Guid Id,
        string Username,
        string Email);

    public class Validator : AbstractValidator<Request>
    {
        public Validator()
        {
            RuleFor(x => x.Username)
                .NotEmpty()
                .MinimumLength(3)
                .MaximumLength(50);
            
            RuleFor(x => x.Email)
                .NotEmpty()
                .EmailAddress();
            
            RuleFor(x => x.Password)
                .NotEmpty()
                .MinimumLength(6);
        }
    }

    public sealed class Endpoint 
        : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("auth/register", Handler)
                .WithTags("Auth")
                .WithName("Register")
                .AllowAnonymous();
        }
    }

    public static async Task<IResult> Handler(
        Request request,
        ApplicationDbContext dbContext,
        IPasswordService passwordService,
        Validator validator,
        ILogger<Endpoint> logger)
    {
        var validationResult = await validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return Results.ValidationProblem(validationResult.ToDictionary());
        }
        
        var existingUser = await dbContext
            .ApplicationUsers
            .FirstOrDefaultAsync(u => u.Username == request.Username || u.Email == request.Email);
        
        if (existingUser != null)
        {
            return Results.Conflict(new { error = "User with this username or email already exists" });
        }
        
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Username = request.Username,
            Email = request.Email,
            PasswordHash = passwordService.HashPassword(request.Password),
            CreatedAt = DateTime.UtcNow,
            TelegramUsername = request
                .TelegramUsername
                ?.TrimStart('@'),
        };

        await dbContext
            .ApplicationUsers
            .AddAsync(user);
        
        await dbContext.SaveChangesAsync();

        logger.LogInformation("User registered: {Username}", user.Username);

        return Results.Ok(
            value: new Response(
                Id: user.Id, 
                Username: user.Username, 
                Email: user.Email));
    }
}