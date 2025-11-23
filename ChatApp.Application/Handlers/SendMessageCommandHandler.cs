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
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException("User not found");
        }

        var content = request.Dto.Content.Trim();

        if (IsStockCommand(content))
        {
            var stockCode = ExtractStockCode(content);
            if (!string.IsNullOrEmpty(stockCode))
            {
                var stockroom = await _roomRepository.GetByIdAsync(request.Dto.RoomId, cancellationToken);
                if (stockroom == null)
                {
                    throw new InvalidOperationException($"Room with id '{request.Dto.RoomId}' not found");
                }

                await _messageBus.PublishAsync("stock_commands", new { StockCode = stockCode, RoomId = request.Dto.RoomId }, cancellationToken);
                _logger.LogInformation("Stock command published: {StockCode} for room {RoomId}", stockCode, request.Dto.RoomId);

                throw new InvalidOperationException("Stock commands are processed asynchronously");
            }
        }

        var room = await _roomRepository.GetByIdAsync(request.Dto.RoomId, cancellationToken);
        if (room == null)
        {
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

        await _messageRepository.AddAsync(message, cancellationToken);

        await _messageBus.PublishAsync("new_messages", new { MessageId = message.Id, RoomId = message.RoomId }, cancellationToken);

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