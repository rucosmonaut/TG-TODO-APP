using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Api.Configurations;
using Api.Data.Models;
using Api.Extensions;
using Api.Services;
using Api.Services.Abstractions;
using FluentValidation;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Shared.Endpoints;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/notification-worker-.txt", 
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7)
    .Enrich.FromLogContext()
    .MinimumLevel.Information()
    .CreateLogger();

var builder = WebApplication.CreateBuilder(args);

builder
    .Services
    .AddEndpointsApiExplorer();

builder
    .Services
    .AddSwaggerGenWithAuth();

builder
    .Services
    .AddDbContext<ApplicationDbContext>(options => 
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder
    .Services
    .AddScoped<IPasswordService, PasswordService>();

var jwtSettingsConfig = builder
    .Configuration
    .GetSection(nameof(JwtSettings))
    .Get<JwtSettings>();

builder
    .Services
    .AddSingleton(jwtSettingsConfig!);

builder
    .Services
    .AddScoped<IJwtService, JwtService>();

builder
    .Services
    .AddAuthorization();

builder
    .Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettingsConfig!.Issuer,
            ValidAudience = jwtSettingsConfig.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(
                key: Encoding
                    .UTF8
                    .GetBytes(jwtSettingsConfig.Secret)),
        };
    });

builder
    .Services
    .AddMassTransit(
        configure: registrationConfigurator =>
        {
            registrationConfigurator.UsingRabbitMq(
                configure: (registrationContext, busFactoryConfigurator) =>
                {
                    busFactoryConfigurator.Host(
                        host: builder.Configuration["RabbitMQ:Host"] ?? "localhost",
                        configure: h =>
                        {
                            h.Username(builder.Configuration["RabbitMQ:Username"] ?? "guest");
                            h.Password(builder.Configuration["RabbitMQ:Password"] ?? "guest");
                        });

                    busFactoryConfigurator.UseMessageRetry(retryConfiguration =>
                    {
                        retryConfiguration.Interval(3, TimeSpan.FromSeconds(5));
                        retryConfiguration.Handle<Npgsql.PostgresException>();
                        retryConfiguration.Ignore<ArgumentNullException>();
                    });
                    
                    busFactoryConfigurator.UseCircuitBreaker(circuitBreakerConfigurator =>
                    {
                        circuitBreakerConfigurator.TrackingPeriod = TimeSpan.FromMinutes(1);
                        circuitBreakerConfigurator.TripThreshold = 15;
                        circuitBreakerConfigurator.ActiveThreshold = 10;
                        circuitBreakerConfigurator.ResetInterval = TimeSpan.FromMinutes(5);
                    });

                    busFactoryConfigurator.ConfigureEndpoints(registrationContext);
                });
        });

builder
    .Services
    .AddValidatorsFromAssembly(typeof(Program).Assembly);

builder
    .Services
    .AddEndpoints();

var app = builder.Build();

app.ApplyMigrations();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    
}

app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapEndpoints();

app.MapPost("/debug-token", (HttpContext context, JwtSettings jwtSettings) =>
{
    if (!context.Request.Headers.TryGetValue("Authorization", out var authHeader))
    {
        return Task.FromResult(Results.BadRequest(new { Error = "No Authorization header" }));
    }
    
    var tokenString = authHeader.ToString().Replace("Bearer ", "");
    
    try
    {
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(tokenString);
        
        var validationResults = new List<string>();
        var isValid = true;
        
        if (jwtToken.Issuer != jwtSettings.Issuer)
        {
            validationResults.Add($"Issuer mismatch: token='{jwtToken.Issuer}', expected='{jwtSettings.Issuer}'");
            isValid = false;
        }
        
        if (!jwtToken.Audiences.Contains(jwtSettings.Audience))
        {
            validationResults.Add($"Audience mismatch: token='{string.Join(", ", jwtToken.Audiences)}', expected='{jwtSettings.Audience}'");
            isValid = false;
        }
        
        if (jwtToken.ValidTo < DateTime.UtcNow)
        {
            validationResults.Add($"Token expired: validTo='{jwtToken.ValidTo:O}', current='{DateTime.UtcNow:O}'");
            isValid = false;
        }
        
        try
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Secret));
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidIssuer = jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };
            
            handler.ValidateToken(tokenString, validationParameters, out _);
            validationResults.Add("Signature validation: SUCCESS");
        }
        catch (Exception ex)
        {
            validationResults.Add($"Signature validation: FAILED - {ex.Message}");
            isValid = false;
        }
        
        return Task.FromResult(Results.Ok(new
        {
            IsValid = isValid,
            TokenInfo = new
            {
                jwtToken.Issuer,
                Audiences = jwtToken.Audiences,
                jwtToken.ValidFrom,
                jwtToken.ValidTo,
                Claims = jwtToken.Claims.Select(c => new { c.Type, c.Value }),
                Header = jwtToken.Header
            },
            ValidationResults = validationResults,
            Settings = new
            {
                jwtSettings.Issuer,
                jwtSettings.Audience,
                SecretLength = jwtSettings.Secret.Length,
                SecretPreview = jwtSettings.Secret.Substring(0, Math.Min(5, jwtSettings.Secret.Length)) + "..."
            }
        }));
    }
    catch (Exception ex)
    {
        return Task.FromResult(Results.BadRequest(new
        {
            Error = ex.Message,
            ExceptionType = ex.GetType().Name
        }));
    }
}).AllowAnonymous();

app
    .MapGet(
        pattern: "/health",
        handler: () => Results.Ok(new { status = "Healthy", timestamp = DateTime.UtcNow }))
    .AllowAnonymous();

app.Run();