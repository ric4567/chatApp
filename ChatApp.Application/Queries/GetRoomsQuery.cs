using ChatApp.Application.DTOs;
using MediatR;

namespace ChatApp.Application.Queries;

public record GetRoomsQuery : IRequest<IEnumerable<RoomDto>>;