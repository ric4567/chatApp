using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Application.Handlers;
using ChatApp.Application.Interfaces;
using ChatApp.Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChatApp.Tests.Unit;

public class RegisterCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly Mock<ILogger<RegisterCommandHandler>> _loggerMock;
    private readonly RegisterCommandHandler _handler;

    public RegisterCommandHandlerTests()
    {
        var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            userStoreMock.Object,
            null!, null!, null!, null!, null!, null!, null!, null!);

        _tokenServiceMock = new Mock<ITokenService>();
        _loggerMock = new Mock<ILogger<RegisterCommandHandler>>();

        _handler = new RegisterCommandHandler(
            _userManagerMock.Object,
            _tokenServiceMock.Object,
            _loggerMock.Object
        );
    }

    [Fact]
    public async Task Handle_ShouldReturnAuthResponse_WhenValidRegistration()
    {
        var userId = Guid.NewGuid();
        var userName = "newuser";
        var email = "newuser@example.com";
        var password = "password123";
        var token = "jwt-token";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName,
            Email = email,
            CreatedAt = DateTime.UtcNow
        };

        var registerDto = new RegisterDto(userName, email, password);
        var command = new RegisterCommand(registerDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync((ApplicationUser?)null);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email))
            .ReturnsAsync((ApplicationUser?)null);

        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), password))
            .ReturnsAsync(IdentityResult.Success)
            .Callback<ApplicationUser, string>((u, p) => { u.Id = userId; });

        _tokenServiceMock.Setup(x => x.GenerateToken(userId, userName))
            .Returns(token);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.Token.Should().Be(token);
        result.UserId.Should().Be(userId);
        result.UserName.Should().Be(userName);

        _userManagerMock.Verify(x => x.FindByNameAsync(userName), Times.Once);
        _userManagerMock.Verify(x => x.FindByEmailAsync(email), Times.Once);
        _userManagerMock.Verify(x => x.CreateAsync(It.Is<ApplicationUser>(u => u.UserName == userName && u.Email == email), password), Times.Once);
        _tokenServiceMock.Verify(x => x.GenerateToken(userId, userName), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowException_WhenUsernameExists()
    {
        var userName = "existinguser";
        var email = "newuser@example.com";
        var password = "password123";

        var existingUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = userName
        };

        var registerDto = new RegisterDto(userName, email, password);
        var command = new RegisterCommand(registerDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync(existingUser);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));

        _userManagerMock.Verify(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        _tokenServiceMock.Verify(x => x.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowException_WhenEmailExists()
    {
        var userName = "newuser";
        var email = "existing@example.com";
        var password = "password123";

        var existingUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = email
        };

        var registerDto = new RegisterDto(userName, email, password);
        var command = new RegisterCommand(registerDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync((ApplicationUser?)null);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email))
            .ReturnsAsync(existingUser);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));

        _userManagerMock.Verify(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        _tokenServiceMock.Verify(x => x.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowException_WhenCreateFails()
    {
        var userName = "newuser";
        var email = "newuser@example.com";
        var password = "weak";

        var registerDto = new RegisterDto(userName, email, password);
        var command = new RegisterCommand(registerDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync((ApplicationUser?)null);

        _userManagerMock.Setup(x => x.FindByEmailAsync(email))
            .ReturnsAsync((ApplicationUser?)null);

        var errors = new[]
        {
            new IdentityError { Code = "PasswordTooShort", Description = "Password is too short" }
        };

        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), password))
            .ReturnsAsync(IdentityResult.Failed(errors));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));

        exception.Message.Should().Contain("User registration failed");
        _tokenServiceMock.Verify(x => x.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }
}