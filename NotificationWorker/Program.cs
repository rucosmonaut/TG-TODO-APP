using MassTransit;
using Microsoft.EntityFrameworkCore;
using NotificationWorker;
using NotificationWorker.Consumers;
using NotificationWorker.Data.Models;
using NotificationWorker.Extensions;
using NotificationWorker.Repositories;
using NotificationWorker.Repositories.Abstractions;
using NotificationWorker.Services;
using NotificationWorker.Services.Abstractions;
using Serilog;
using Telegram.Bot;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/notification-worker-.txt", 
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 7)
    .Enrich.FromLogContext()
    .MinimumLevel.Information()
    .CreateLogger();

try
{
    Log.Information("Starting Notification Worker");

    var builder = Host.CreateApplicationBuilder(args);
    
    var telegramToken = builder.Configuration["Telegram:BotToken"] 
                       ?? Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN");
    
    if (string.IsNullOrEmpty(telegramToken))
    {
        throw new InvalidOperationException("Telegram bot token is not configured");
    }
    
    var connectionString = builder.Configuration.GetConnectionString("PostgresConnection");
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseNpgsql(connectionString));
    
    builder.Services.AddScoped<IUserConnectionRepository, UserConnectionRepository>();
    
    builder
        .Services
        .AddSingleton<ITelegramBotClient>(_ => new TelegramBotClient(telegramToken));
    
    builder
        .Services
        .AddScoped<ITelegramBotService, TelegramBotService>();
    
    builder
        .Services
        .AddSingleton<TelegramBotPollingService>();
    
    builder
        .Services
        .AddHostedService(serviceProvider => serviceProvider.GetRequiredService<TelegramBotPollingService>());
    
    builder
        .Services
        .AddMassTransit(
        configure: busRegistrationConfigurator =>
    {
        busRegistrationConfigurator.AddConsumer<TaskCreatedConsumer>();
        busRegistrationConfigurator.AddConsumer<TaskStatusChangedConsumer>();
        busRegistrationConfigurator.AddConsumer<TaskUpdatedConsumer>();
        busRegistrationConfigurator.AddConsumer<TaskDeletedConsumer>();
        busRegistrationConfigurator.AddConsumer<TelegramConnectedConsumer>();

        busRegistrationConfigurator.UsingRabbitMq((context, cfg) =>
        {
            cfg.Host(builder.Configuration["RabbitMQ:Host"] ?? "localhost", h =>
            {
                h.Username(builder.Configuration["RabbitMQ:Username"] ?? "guest");
                h.Password(builder.Configuration["RabbitMQ:Password"] ?? "guest");
            });
            
            cfg.UseMessageRetry(r => 
            {
                r.Interval(3, TimeSpan.FromSeconds(5));
                r.Handle<HttpRequestException>();
                r.Handle<TimeoutException>();
            });
            
            cfg.ConfigureEndpoints(context);
        });
    });
    
    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();

    host.ApplyMigrations();
    
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}