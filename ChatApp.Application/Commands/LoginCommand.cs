using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Commands;

public record LoginCommand(LoginDto Dto) : IRequest<AuthResponseDto?>;