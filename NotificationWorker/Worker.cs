using MassTransit;
using NotificationWorker.Data.Models;
using Telegram.Bot;

namespace NotificationWorker;
  
public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IServiceProvider _services;
    private readonly IHostApplicationLifetime _hostLifetime;

    public Worker(
        ILogger<Worker> logger,
        IServiceProvider services,
        IHostApplicationLifetime hostLifetime)
    {
        _logger = logger;
        _services = services;
        _hostLifetime = hostLifetime;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Worker started at: {time}", DateTimeOffset.Now);

        try
        {
            await using (var scope = _services.CreateAsyncScope())
            {
                // Проверяем Telegram
                var botClient = scope.ServiceProvider.GetRequiredService<ITelegramBotClient>();
                var me = await botClient.GetMe(stoppingToken);
                _logger.LogInformation("Telegram bot connected: @{Username}", me.Username);

                // Проверяем базу данных
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var canConnect = await dbContext.Database.CanConnectAsync(stoppingToken);
                _logger.LogInformation("Database connection: {Status}", canConnect ? "OK" : "FAILED");

                // Проверяем RabbitMQ через MassTransit
                var busControl = scope.ServiceProvider.GetRequiredService<IBusControl>();
                await busControl.StartAsync(stoppingToken);
                _logger.LogInformation("RabbitMQ connected");
            }

            // Держим воркер живым
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                _logger.LogDebug("Worker heartbeat at: {time}", DateTimeOffset.Now);
            }
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Fatal error in worker");
            _hostLifetime.StopApplication();
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Worker stopping at: {time}", DateTimeOffset.Now);
        
        // Останавливаем MassTransit
        await using (var scope = _services.CreateAsyncScope())
        {
            var busControl = scope.ServiceProvider.GetRequiredService<IBusControl>();
            await busControl.StopAsync(cancellationToken);
        }

        await base.StopAsync(cancellationToken);
    }
}