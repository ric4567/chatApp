namespace ChatApp.Application.DTOs;

public record RoomDto(Guid Id, string Name, string Description, DateTime CreatedAt);