using ChatApp.Application.DTOs;
using ChatApp.Application.Queries;
using ChatApp.Domain.Interfaces;
using MediatR;

namespace ChatApp.Application.Handlers;

public class GetRoomsQueryHandler : IRequestHandler<GetRoomsQuery, IEnumerable<RoomDto>>
{
    private readonly IRoomRepository _roomRepository;

    public GetRoomsQueryHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<IEnumerable<RoomDto>> Handle(GetRoomsQuery request, CancellationToken cancellationToken)
    {
        var rooms = await _roomRepository.GetAllAsync(cancellationToken);

        return rooms.Select(r => new RoomDto(
            r.Id,
            r.Name,
            r.Description,
            r.CreatedAt
        ));
    }
}