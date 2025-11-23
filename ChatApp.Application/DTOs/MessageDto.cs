namespace ChatApp.Application.DTOs;

public record MessageDto(Guid Id,
                         Guid UserId,
                         string UserName,
                         Guid RoomId,
                         string RoomName,
                         string Content,
                         DateTime CreatedAt,
                         bool IsBotMessage);