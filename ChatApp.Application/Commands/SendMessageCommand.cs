using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Commands;

public record SendMessageCommand(Guid UserId, SendMessageDto Dto) : IRequest<MessageDto>;