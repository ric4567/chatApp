using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace ChatApp.Infrastructure.Services;

public class StockCommandBotService : BackgroundService
{
    private readonly IMessageBus _messageBus;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly ILogger<StockCommandBotService> _logger;
    private readonly Guid BotUserId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    public StockCommandBotService(
        IMessageBus messageBus,
        IServiceScopeFactory serviceScopeFactory,
        ILogger<StockCommandBotService> logger)
    {
        _messageBus = messageBus;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("StockCommandBotService is starting...");

        try
        {
            await _messageBus.SubscribeAsync<Dictionary<string, object>>(
                "stock_commands",
                async (message, ct) =>
                {
                    _logger.LogInformation("Received stock command message: {Message}",
                        JsonSerializer.Serialize(message));

                    if (message.TryGetValue("StockCode", out var stockCodeObj))
                    {
                        string? stockCode = null;
                        Guid? roomId = null;

                        if (stockCodeObj is JsonElement jsonElement)
                        {
                            stockCode = jsonElement.GetString();
                        }
                        else
                        {
                            stockCode = stockCodeObj?.ToString();
                        }

                        if (message.TryGetValue("RoomId", out var roomIdObj))
                        {
                            if (roomIdObj is JsonElement roomIdElement && roomIdElement.ValueKind == JsonValueKind.String)
                            {
                                if (Guid.TryParse(roomIdElement.GetString(), out var parsedRoomId))
                                {
                                    roomId = parsedRoomId;
                                }
                            }
                            else if (roomIdObj is string roomIdString && Guid.TryParse(roomIdString, out var parsedRoomId))
                            {
                                roomId = parsedRoomId;
                            }
                        }

                        if (!string.IsNullOrWhiteSpace(stockCode))
                        {
                            _logger.LogInformation("Processing stock code: {StockCode} for room {RoomId}", stockCode, roomId);
                            await ProcessStockCommand(stockCode, roomId, ct);
                        }
                        else
                        {
                            _logger.LogWarning("StockCode is null or empty in message");
                        }
                    }
                    else
                    {
                        _logger.LogWarning("StockCode key not found in message. Available keys: {Keys}",
                            string.Join(", ", message.Keys));
                    }
                },
                stoppingToken
            );

            _logger.LogInformation("StockCommandBotService subscribed to stock_commands queue");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subscribing to stock_commands queue");
            throw;
        }

        _logger.LogInformation("StockCommandBotService is running and waiting for messages...");
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task ProcessStockCommand(string stockCode, Guid? roomId, CancellationToken cancellationToken)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var stockService = scope.ServiceProvider.GetRequiredService<IStockService>();

        try
        {
            _logger.LogInformation("Processing stock command: {StockCode} for room {RoomId}", stockCode, roomId);

            if (!roomId.HasValue)
            {
                _logger.LogWarning("RoomId is missing for stock command: {StockCode}", stockCode);
                return;
            }

            var stockQuote = await stockService.GetStockQuoteAsync(stockCode, cancellationToken);

            if (stockQuote == null)
            {
                _logger.LogWarning("Stock quote not found for {StockCode}", stockCode);
                await PostBotMessage($"Stock quote not found for {stockCode}", roomId.Value, cancellationToken, scope);
                return;
            }

            var botMessage = stockQuote.FormatMessage();
            await PostBotMessage(botMessage, roomId.Value, cancellationToken, scope);

            _logger.LogInformation("Stock command processed successfully: {StockCode}", stockCode);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing stock command: {StockCode}", stockCode);
            if (roomId.HasValue)
            {
                await PostBotMessage($"Error fetching stock quote for {stockCode}. Please try again later.", roomId.Value, cancellationToken, scope);
            }
        }
    }

    private async Task PostBotMessage(string content, Guid roomId, CancellationToken cancellationToken, IServiceScope scope)
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var messageRepository = scope.ServiceProvider.GetRequiredService<IMessageRepository>();
        var roomRepository = scope.ServiceProvider.GetRequiredService<IRoomRepository>();

        var room = await roomRepository.GetByIdAsync(roomId, cancellationToken);
        if (room == null)
        {
            _logger.LogWarning("Room {RoomId} not found, cannot post bot message", roomId);
            return;
        }

        var botUser = await userManager.FindByIdAsync(BotUserId.ToString());
        if (botUser == null)
        {
            botUser = new ApplicationUser
            {
                Id = BotUserId,
                UserName = "bot",
                Email = "bot@chatapp.local",
                CreatedAt = DateTime.UtcNow
            };
            var result = await userManager.CreateAsync(botUser, Guid.NewGuid().ToString() + "BotPassword123!");
            if (!result.Succeeded)
            {
                _logger.LogError("Failed to create bot user: {Errors}", string.Join(", ", result.Errors.Select(e => e.Description)));
                return;
            }
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            UserId = BotUserId,
            RoomId = roomId,
            Content = content,
            CreatedAt = DateTime.UtcNow,
            IsBotMessage = true
        };

        await messageRepository.AddAsync(message, cancellationToken);

        await _messageBus.PublishAsync("new_messages", new Dictionary<string, object> { { "MessageId", message.Id }, { "RoomId", roomId } }, cancellationToken);
    }
}