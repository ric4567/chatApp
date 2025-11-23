using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Queries;

public record GetMessagesQuery(Guid RoomId) : IRequest<IEnumerable<MessageDto>>;