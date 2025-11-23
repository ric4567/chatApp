using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using MediatR;

namespace ChatApp.Application.Handlers;

public class CreateRoomCommandHandler : IRequestHandler<CreateRoomCommand, RoomDto>
{
    private readonly IRoomRepository _roomRepository;

    public CreateRoomCommandHandler(IRoomRepository roomRepository)
    {
        _roomRepository = roomRepository;
    }

    public async Task<RoomDto> Handle(CreateRoomCommand request, CancellationToken cancellationToken)
    {
        var existingRoom = await _roomRepository.GetByNameAsync(request.Dto.Name, cancellationToken);
        if (existingRoom != null)
        {
            throw new InvalidOperationException($"Room with name '{request.Dto.Name}' already exists");
        }

        var room = new Room
        {
            Id = Guid.NewGuid(),
            Name = request.Dto.Name.Trim(),
            Description = request.Dto.Description?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        await _roomRepository.AddAsync(room, cancellationToken);

        return new RoomDto(
            room.Id,
            room.Name,
            room.Description,
            room.CreatedAt
        );
    }
}