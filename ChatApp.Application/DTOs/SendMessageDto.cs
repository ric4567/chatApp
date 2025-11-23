namespace ChatApp.Application.DTOs;

public record SendMessageDto(string Content, Guid RoomId);