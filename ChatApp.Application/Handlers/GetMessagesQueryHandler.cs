using ChatApp.Application.DTOs;
using ChatApp.Application.Queries;
using ChatApp.Domain.Interfaces;
using MediatR;

namespace ChatApp.Application.Handlers;

public class GetMessagesQueryHandler : IRequestHandler<GetMessagesQuery, IEnumerable<MessageDto>>
{
    private readonly IMessageRepository _messageRepository;
    private const int MessageLimit = 50;

    public GetMessagesQueryHandler(IMessageRepository messageRepository)
    {
        _messageRepository = messageRepository;
    }

    public async Task<IEnumerable<MessageDto>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        var messages = await _messageRepository.GetLastMessagesByRoomAsync(request.RoomId, MessageLimit, cancellationToken);

        return messages.Select(m => new MessageDto(
            m.Id,
            m.UserId,
            m.User.UserName ?? string.Empty,
            m.RoomId,
            m.Room.Name,
            m.Content,
            m.CreatedAt,
            m.IsBotMessage
        ));
    }
}