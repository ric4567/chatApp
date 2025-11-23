namespace ChatApp.Application.DTOs;

public record RegisterDto(string UserName,
                          string Email,
                          string Password);