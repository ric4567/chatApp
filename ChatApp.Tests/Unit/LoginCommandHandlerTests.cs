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

public class LoginCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<SignInManager<ApplicationUser>> _signInManagerMock;
    private readonly Mock<ITokenService> _tokenServiceMock;
    private readonly Mock<ILogger<LoginCommandHandler>> _loggerMock;
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        var userStoreMock = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            userStoreMock.Object,
            null!, null!, null!, null!, null!, null!, null!, null!);

        var contextAccessorMock = new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        var claimsPrincipalFactoryMock = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var optionsAccessorMock = new Mock<Microsoft.Extensions.Options.IOptions<IdentityOptions>>();
        var loggerFactoryMock = new Mock<ILoggerFactory>();
        var loggerSignInMock = new Mock<ILogger<SignInManager<ApplicationUser>>>();
        var schemesMock = new Mock<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>();
        var confirmationMock = new Mock<IUserConfirmation<ApplicationUser>>();

        _signInManagerMock = new Mock<SignInManager<ApplicationUser>>(
            _userManagerMock.Object,
            contextAccessorMock.Object,
            claimsPrincipalFactoryMock.Object,
            optionsAccessorMock.Object,
            loggerSignInMock.Object,
            schemesMock.Object,
            confirmationMock.Object);

        _tokenServiceMock = new Mock<ITokenService>();
        _loggerMock = new Mock<ILogger<LoginCommandHandler>>();

        _handler = new LoginCommandHandler(
            _userManagerMock.Object,
            _signInManagerMock.Object,
            _tokenServiceMock.Object,
            _loggerMock.Object
        );
    }

    [Fact]
    public async Task Handle_ShouldReturnAuthResponse_WhenValidCredentials()
    {
        var userId = Guid.NewGuid();
        var userName = "testuser";
        var password = "password123";
        var token = "jwt-token";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName,
            Email = "test@example.com"
        };

        var loginDto = new LoginDto(userName, password);
        var command = new LoginCommand(loginDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync(user);

        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, password, true))
            .ReturnsAsync(SignInResult.Success);

        _tokenServiceMock.Setup(x => x.GenerateToken(userId, userName))
            .Returns(token);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result!.Token.Should().Be(token);
        result.UserId.Should().Be(userId);
        result.UserName.Should().Be(userName);

        _userManagerMock.Verify(x => x.FindByNameAsync(userName), Times.Once);
        _signInManagerMock.Verify(x => x.CheckPasswordSignInAsync(user, password, true), Times.Once);
        _tokenServiceMock.Verify(x => x.GenerateToken(userId, userName), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldReturnNull_WhenUserNotFound()
    {
        var userName = "nonexistent";
        var password = "password123";
        var loginDto = new LoginDto(userName, password);
        var command = new LoginCommand(loginDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync((ApplicationUser?)null);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeNull();
        _signInManagerMock.Verify(x => x.CheckPasswordSignInAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never);
        _tokenServiceMock.Verify(x => x.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldReturnNull_WhenInvalidPassword()
    {
        var userId = Guid.NewGuid();
        var userName = "testuser";
        var password = "wrongpassword";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName
        };

        var loginDto = new LoginDto(userName, password);
        var command = new LoginCommand(loginDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync(user);

        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, password, true))
            .ReturnsAsync(SignInResult.Failed);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeNull();
        _tokenServiceMock.Verify(x => x.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldReturnNull_WhenUserIsLockedOut()
    {
        var userId = Guid.NewGuid();
        var userName = "testuser";
        var password = "password123";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName
        };

        var loginDto = new LoginDto(userName, password);
        var command = new LoginCommand(loginDto);

        _userManagerMock.Setup(x => x.FindByNameAsync(userName))
            .ReturnsAsync(user);

        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, password, true))
            .ReturnsAsync(SignInResult.LockedOut);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().BeNull();
        _tokenServiceMock.Verify(x => x.GenerateToken(It.IsAny<Guid>(), It.IsAny<string>()), Times.Never);
    }
}