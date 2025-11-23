using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Commands;

public record RegisterCommand(RegisterDto Dto) : IRequest<AuthResponseDto>;