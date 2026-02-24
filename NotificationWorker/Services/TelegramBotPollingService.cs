using System.Net.Http.Json;
using NotificationWorker.Repositories.Abstractions;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace NotificationWorker.Services;

public class TelegramBotPollingService(
    ITelegramBotClient botClient,
    IServiceProvider services,
    ILogger<TelegramBotPollingService> logger,
    IConfiguration configuration)
    : BackgroundService
{
    private class ValidateTokenResponse
    {
        public bool Success { get; set; }
        
        public string? Message { get; set; }
        
        public Guid? UserId { get; set; }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates =
            [
                UpdateType.Message,
                UpdateType.CallbackQuery
            ]
        };

        var me = await botClient.GetMe(stoppingToken);
        
        logger.LogInformation(
            "Bot started: @{Username}", 
            me.Username);

        botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandleErrorAsync,
            receiverOptions: receiverOptions,
            cancellationToken: stoppingToken
        );
        
        await Task.Delay(-1, stoppingToken);
    }

    private async Task HandleUpdateAsync(
        ITelegramBotClient botClient, 
        Update update, 
        CancellationToken cancellationToken)
    {
        try
        {
            switch (update.Type)
            {
                case UpdateType.Message:
                    await HandleMessageAsync(
                        message: update.Message!, 
                        cancellationToken: cancellationToken);
                    break;
                    
                case UpdateType.CallbackQuery:
                    await HandleCallbackQueryAsync(
                        callbackQuery: update.CallbackQuery!, 
                        cancellationToken: cancellationToken);
                    break;
                case UpdateType.Unknown:
                case UpdateType.InlineQuery:
                case UpdateType.ChosenInlineResult:
                case UpdateType.EditedMessage:
                case UpdateType.ChannelPost:
                case UpdateType.EditedChannelPost:
                case UpdateType.ShippingQuery:
                case UpdateType.PreCheckoutQuery:
                case UpdateType.Poll:
                case UpdateType.PollAnswer:
                case UpdateType.MyChatMember:
                case UpdateType.ChatMember:
                case UpdateType.ChatJoinRequest:
                case UpdateType.MessageReaction:
                case UpdateType.MessageReactionCount:
                case UpdateType.ChatBoost:
                case UpdateType.RemovedChatBoost:
                case UpdateType.BusinessConnection:
                case UpdateType.BusinessMessage:
                case UpdateType.EditedBusinessMessage:
                case UpdateType.DeletedBusinessMessages:
                case UpdateType.PurchasedPaidMedia:
                default:
                    throw new ArgumentOutOfRangeException("");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error handling update");
        }
    }

    private async Task HandleMessageAsync(
        Message message, 
        CancellationToken cancellationToken)
    {
        if (message.Text == null)
        {
            return;
        }

        logger.LogDebug(
            "Received message from {ChatId}: {Text}", 
            message.Chat.Id, message.Text);

        var text = message.Text.Trim();

        if (text == "/start")
        {
            await SendWelcomeMessage(
                chatId: message
                    .Chat
                    .Id, 
                username: message
                    .Chat
                    .Username, 
                firstName: message
                    .Chat
                    .FirstName, 
                lastName: message
                    .Chat
                    .LastName, 
                cancellationToken);
        }
        else if (text == "/help")
        {
            await SendHelpMessage(
                chatId: message.Chat.Id, 
                cancellationToken: cancellationToken);
        }
        else if (text == "/status")
        {
            await CheckConnectionStatus(
                chatId: message.Chat.Id, 
                cancellationToken: cancellationToken);
        }
        else if (text == "/connect")
        {
            await SendConnectInstructions(
                chatId: message.Chat.Id, 
                cancellationToken: cancellationToken);
        }
        else if (text.StartsWith("/connect "))
        {
            var token = text[9..].Trim();
            
            await ConnectWithToken(
                chatId: message.Chat.Id, 
                token: token, 
                username: message.Chat.Username, 
                firstName: message.Chat.FirstName, 
                lastName: message.Chat.LastName, 
                cancellationToken: cancellationToken);
        }
        else
        {
            await SendUnknownCommand(
                chatId: message.Chat.Id, 
                cancellationToken: cancellationToken);
        }
    }

    private async Task ConnectWithToken(
        long chatId, 
        string token, 
        string? username, 
        string? firstName,
        string? lastName, 
        CancellationToken cancellationToken)
{
    try
    {
        using var httpClient = new HttpClient();

        var apiUrl = configuration["Api:BaseUrl"] ?? "http://todo-api:5000";
        
        httpClient.BaseAddress = new Uri(apiUrl);
        
        var request = new
        {
            Token = token,
            ChatId = chatId,
            Username = username,
            FirstName = firstName,
            LastName = lastName
        };

        var response = await httpClient.PostAsJsonAsync(
            requestUri: "auth/validate-connection-token",
            value: request,
            cancellationToken: cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ValidateTokenResponse>(cancellationToken);
            
            if (result?.Success == true)
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: result.Message ?? "✅ Telegram успешно подключен!",
                    cancellationToken: cancellationToken);
            }
            else
            {
                await botClient.SendMessage(
                    chatId: chatId,
                    text: result?.Message ?? "❌ Ошибка подключения. Попробуйте позже.",
                    cancellationToken: cancellationToken);
            }
        }
        else
        {
            logger.LogError("API returned {StatusCode} for token validation", response.StatusCode);
            await botClient.SendMessage(
                chatId: chatId,
                text: "❌ Ошибка сервера. Попробуйте позже.",
                cancellationToken: cancellationToken);
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error connecting with token for chat {ChatId}", chatId);
        
        await botClient.SendMessage(
            chatId: chatId,
            text: "❌ Произошла ошибка. Попробуйте позже.",
            cancellationToken: cancellationToken);
    }
}
    
    private async Task HandleCallbackQueryAsync(
        CallbackQuery callbackQuery, 
        CancellationToken cancellationToken)
    {
        var data = callbackQuery.Data;
        logger.LogDebug("Received callback: {Data}", data);

        if (data?.StartsWith("view_") == true)
        {
            var taskId = data[5..];

            await botClient.AnswerCallbackQuery(
                callbackQueryId: callbackQuery.Id,
                text: $"Задача {taskId}",
                showAlert: true,
                cancellationToken: cancellationToken);
        }

        await botClient.AnswerCallbackQuery(
            callbackQueryId: callbackQuery.Id,
            cancellationToken: cancellationToken);
    }

    private Task HandleErrorAsync(
        ITelegramBotClient botClient, 
        Exception exception, 
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception: exception, 
            message: "Telegram bot error");
        
        return Task.CompletedTask;
    }

    private async Task SendWelcomeMessage(
        long chatId, 
        string? username, 
        string? firstName, 
        string? lastName, 
        CancellationToken cancellationToken)
    {
        var fullName = firstName is not null
                       && lastName is not null
            ? firstName + " " + lastName
            : null;
        
        var name = fullName 
                   ?? username 
                   ?? "пользователь";
        
        var message = $"👋 *Добро пожаловать, {name}!*\n\n" +
                      "Я бот для уведомлений Todo App.\n\n" +
                      "📌 *Как подключиться:*\n" +
                      "1️⃣ Войдите в приложение Todo App\n" +
                      "2️⃣ Получите токен:\n" +
                      "   `POST /auth/connect-token`\n" +
                      "3️⃣ Отправьте мне команду:\n" +
                      "   `/connect ВАШ_ТОКЕН`\n\n" +
                      "🔧 *Команды:*\n" +
                      "/help - список всех команд\n" +
                      "/status - проверить подключение\n" +
                      "/connect - инструкция по подключению\n\n" +
                      $"Ваш Chat ID: `{chatId}`";

        await botClient.SendMessage(
            chatId: chatId, 
            text: message,
            cancellationToken: cancellationToken);
    }
    
    private async Task SendConnectInstructions(
        long chatId, 
        CancellationToken cancellationToken = default)
    {
        var message = "🔗 *Как подключить аккаунт*\n\n" +
                      $"1️⃣ Скопируйте этот токен {chatId}\n\n" +
                      "2️⃣ Войдите в Todo App\n" +
                      "3️⃣ Выполните команду в приложении:\n" +
                      "   `POST /telegram/connect`\n\n" +
                      "✅ Готово! Теперь вы будете получать уведомления.";

        await botClient.SendMessage(
            chatId: chatId, 
            text: message,
            cancellationToken: cancellationToken);
    }
    
    private async Task SendUnknownCommand(
        long chatId, 
        CancellationToken cancellationToken = default)
    {
        await botClient.SendMessage(
            chatId: chatId,
            text: "❓ Неизвестная команда. Отправьте /help для списка команд.",
            cancellationToken: cancellationToken);
    }

    private async Task SendHelpMessage(
        long chatId,
        CancellationToken cancellationToken = default)
    {
        const string help = "📚 *Команды бота*\n\n" +
                            "/start - приветствие\n" +
                            "/help - эта справка\n" +
                            "/status - проверить подключение к API";

        await botClient.SendMessage(
            chatId: chatId, 
            text: help, 
            parseMode: ParseMode.Markdown,
            cancellationToken: cancellationToken);
    }

    private async Task CheckConnectionStatus(
        long chatId,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        
        var connectionRepo = scope
            .ServiceProvider
            .GetRequiredService<IUserConnectionRepository>();
        
        var connection = await connectionRepo.GetByChatIdAsync(chatId);
        
        if (connection != null)
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: $"✅ *Подключение активно*\n\n" +
                      $"Подключено: {connection.ConnectedAt:dd.MM.yyyy HH:mm}\n" +
                      $"User ID: `{connection.UserId}`",
                parseMode: ParseMode.Markdown,
                cancellationToken: cancellationToken);
        }
        else
        {
            await botClient.SendMessage(
                chatId: chatId,
                text: "❌ *Нет подключения*\n\n" +
                      "Чтобы получать уведомления:\n" +
                      "1. Зарегистрируйтесь в Todo API\n" +
                      "2. Подключите Telegram через API\n" +
                      "3. Отправьте /start еще раз",
                parseMode: ParseMode.Markdown,
                cancellationToken: cancellationToken);
        }
    }
}