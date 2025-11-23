using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Queries;

public record GetRoomByIdQuery(Guid RoomId) : IRequest<RoomDto?>;