using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Commands;

public record CreateRoomCommand(CreateRoomDto Dto) : IRequest<RoomDto>;