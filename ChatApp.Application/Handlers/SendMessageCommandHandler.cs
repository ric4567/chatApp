using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace ChatApp.Application.Handlers;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, MessageDto>
{
    private readonly IMessageRepository _messageRepository;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRoomRepository _roomRepository;
    private readonly IMessageBus _messageBus;
    private readonly ILogger<SendMessageCommandHandler> _logger;

    public SendMessageCommandHandler(IMessageRepository messageRepository,
                                     UserManager<ApplicationUser> userManager,
                                     IRoomRepository roomRepository,
                                     IMessageBus messageBus,
                                     ILogger<SendMessageCommandHandler> logger)
    {
        _messageRepository = messageRepository;
        _userManager = userManager;
        _roomRepository = roomRepository;
        _messageBus = messageBus;
        _logger = logger;
    }

    public async Task<MessageDto> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (request.Dto == null)
        {
            throw new ArgumentException("Message DTO cannot be null", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.Dto.Content))
        {
            throw new ArgumentException("Message content cannot be empty", nameof(request));
        }

        if (request.Dto.RoomId == Guid.Empty)
        {
            throw new ArgumentException("Room ID cannot be empty", nameof(request));
        }

        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null)
        {
            _logger.LogWarning("User not found: {UserId}", request.UserId);
            throw new InvalidOperationException("User not found");
        }

        var content = request.Dto.Content.Trim();

        if (content.Length > 1000)
        {
            _logger.LogWarning("Message content too long: {Length} characters", content.Length);
            throw new ArgumentException("Message content cannot exceed 1000 characters", nameof(request));
        }

        if (IsStockCommand(content))
        {
            var stockCode = ExtractStockCode(content);
            if (!string.IsNullOrEmpty(stockCode))
            {
                if (stockCode.Length > 20)
                {
                    _logger.LogWarning("Stock code too long: {StockCode}", stockCode);
                    throw new ArgumentException("Stock code cannot exceed 20 characters", nameof(request));
                }

                var stockroom = await _roomRepository.GetByIdAsync(request.Dto.RoomId, cancellationToken);
                if (stockroom == null)
                {
                    _logger.LogWarning("Room not found for stock command: {RoomId}", request.Dto.RoomId);
                    throw new InvalidOperationException($"Room with id '{request.Dto.RoomId}' not found");
                }

                try
                {
                    await _messageBus.PublishAsync("stock_commands", new { StockCode = stockCode, RoomId = request.Dto.RoomId }, cancellationToken);
                    _logger.LogInformation("Stock command published: {StockCode} for room {RoomId}", stockCode, request.Dto.RoomId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to publish stock command: {StockCode}", stockCode);
                    throw new InvalidOperationException("Failed to process stock command. Please try again later.", ex);
                }

                throw new InvalidOperationException("Stock commands are processed asynchronously");
            }
            else
            {
                _logger.LogWarning("Empty stock code in command: {Content}", content);
                throw new ArgumentException("Stock code cannot be empty", nameof(request));
            }
        }

        var room = await _roomRepository.GetByIdAsync(request.Dto.RoomId, cancellationToken);
        if (room == null)
        {
            _logger.LogWarning("Room not found: {RoomId}", request.Dto.RoomId);
            throw new InvalidOperationException($"Room with id '{request.Dto.RoomId}' not found");
        }

        var message = new Message
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            RoomId = request.Dto.RoomId,
            Content = content,
            CreatedAt = DateTime.UtcNow,
            IsBotMessage = false
        };

        try
        {
            await _messageRepository.AddAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save message to database");
            throw new InvalidOperationException("Failed to save message. Please try again later.", ex);
        }

        try
        {
            await _messageBus.PublishAsync("new_messages", new { MessageId = message.Id, RoomId = message.RoomId }, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to publish message notification, but message was saved");
        }

        _logger.LogInformation("Message sent by user {UserId} in room {RoomId}: {Content}", request.UserId, request.Dto.RoomId, content);

        return new MessageDto(
            message.Id,
            message.UserId,
            user.UserName!,
            message.RoomId,
            room.Name,
            message.Content,
            message.CreatedAt,
            message.IsBotMessage
        );
    }

    private static bool IsStockCommand(string content)
    {
        return content.StartsWith("/stock=", StringComparison.OrdinalIgnoreCase);
    }

    private static string ExtractStockCode(string content)
    {
        if (!IsStockCommand(content))
            return string.Empty;

        var parts = content.Split('=', 2);
        return parts.Length == 2 ? parts[1].Trim() : string.Empty;
    }
}