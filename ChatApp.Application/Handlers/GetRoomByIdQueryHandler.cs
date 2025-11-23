using ChatApp.Application.DTOs;
using ChatApp.Application.Queries;
using ChatApp.Domain.Interfaces;
using MediatR;

namespace ChatApp.Application.Handlers;

public class GetRoomByIdQueryHandler : IRequestHandler<GetRoomByIdQuery, RoomDto?>
{
    private readonly IRoomRepository _roomRepository;

    public GetRoomByIdQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<RoomDto?> Handle(GetRoomByIdQuery request, CancellationToken cancellationToken)
    {
        var room = await _roomRepository.GetByIdAsync(request.RoomId, cancellationToken);

        if (room == null)
            return null;

        return new RoomDto(
            room.Id,
            room.Name,
            room.Description,
            room.CreatedAt
        );
    }
}