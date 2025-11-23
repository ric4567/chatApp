namespace ChatApp.Application.Interfaces;

public interface ITokenService
{
    string GenerateToken(Guid userId, string userName);
}