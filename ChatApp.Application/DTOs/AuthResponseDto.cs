namespace ChatApp.Application.DTOs;

public record AuthResponseDto(string Token,
                              Guid UserId,
                              string UserName);