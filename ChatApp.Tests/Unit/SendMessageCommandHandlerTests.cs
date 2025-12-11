using ChatApp.Application.Commands;
using ChatApp.Application.DTOs;
using ChatApp.Application.Handlers;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ChatApp.Tests.Unit;

public class SendMessageCommandHandlerTests
{
    private readonly Mock<IMessageRepository> _messageRepositoryMock;
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<IRoomRepository> _roomRepositoryMock;
    private readonly Mock<IMessageBus> _messageBusMock;
    private readonly Mock<ILogger<SendMessageCommandHandler>> _loggerMock;
    private readonly SendMessageCommandHandler _handler;

    public SendMessageCommandHandlerTests()
    {
        _messageRepositoryMock = new Mock<IMessageRepository>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            null!, null!, null!, null!, null!, null!, null!, null!);
        _roomRepositoryMock = new Mock<IRoomRepository>();
        _messageBusMock = new Mock<IMessageBus>();
        _loggerMock = new Mock<ILogger<SendMessageCommandHandler>>();

        _handler = new SendMessageCommandHandler(
            _messageRepositoryMock.Object,
            _userManagerMock.Object,
            _roomRepositoryMock.Object,
            _messageBusMock.Object,
            _loggerMock.Object
        );
    }

    [Fact]
    public async Task Handle_ShouldCreateMessage_WhenValidRequest()
    {
        var userId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var content = "Hello, world!";
        var userName = "testuser";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName,
            Email = "test@example.com"
        };

        var room = new Room
        {
            Id = roomId,
            Name = "General",
            Description = "General room"
        };

        var dto = new SendMessageDto(content, roomId);
        var command = new SendMessageCommand(userId, dto);

        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString()))
            .ReturnsAsync(user);

        _roomRepositoryMock.Setup(x => x.GetByIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        _messageRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Message m, CancellationToken ct) => m);

        _messageBusMock.Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.UserId.Should().Be(userId);
        result.RoomId.Should().Be(roomId);
        result.Content.Should().Be(content);
        result.UserName.Should().Be(userName);
        result.RoomName.Should().Be(room.Name);
        result.IsBotMessage.Should().BeFalse();

        _messageRepositoryMock.Verify(x => x.AddAsync(
            It.Is<Message>(m => m.UserId == userId && m.RoomId == roomId && m.Content == content),
            It.IsAny<CancellationToken>()), Times.Once);

        _messageBusMock.Verify(x => x.PublishAsync(
            "new_messages",
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldThrowException_WhenUserNotFound()
    {
        var userId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var dto = new SendMessageDto("Hello", roomId);
        var command = new SendMessageCommand(userId, dto);

        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString()))
            .ReturnsAsync((ApplicationUser?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));

        _messageRepositoryMock.Verify(x => x.AddAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldThrowException_WhenRoomNotFound()
    {
        var userId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var content = "Hello";
        var userName = "testuser";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName
        };

        var dto = new SendMessageDto(content, roomId);
        var command = new SendMessageCommand(userId, dto);

        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString()))
            .ReturnsAsync(user);

        _roomRepositoryMock.Setup(x => x.GetByIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Room?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));

        _messageRepositoryMock.Verify(x => x.AddAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldPublishStockCommand_WhenStockCommandDetected()
    {
        var userId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var stockCode = "msft.us";
        var content = $"/stock={stockCode}";
        var userName = "testuser";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName
        };

        var room = new Room
        {
            Id = roomId,
            Name = "General"
        };

        var dto = new SendMessageDto(content, roomId);
        var command = new SendMessageCommand(userId, dto);

        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString()))
            .ReturnsAsync(user);

        _roomRepositoryMock.Setup(x => x.GetByIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        _messageBusMock.Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _handler.Handle(command, CancellationToken.None));

        _messageBusMock.Verify(x => x.PublishAsync(
            "stock_commands",
            It.Is<object>(m => m.ToString()!.Contains(stockCode)),
            It.IsAny<CancellationToken>()), Times.Once);

        _messageRepositoryMock.Verify(x => x.AddAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldTrimContent_WhenContentHasWhitespace()
    {
        var userId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var content = "  Hello, world!  ";
        var trimmedContent = "Hello, world!";
        var userName = "testuser";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName
        };

        var room = new Room
        {
            Id = roomId,
            Name = "General"
        };

        var dto = new SendMessageDto(content, roomId);
        var command = new SendMessageCommand(userId, dto);

        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString()))
            .ReturnsAsync(user);

        _roomRepositoryMock.Setup(x => x.GetByIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        _messageRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Message m, CancellationToken ct) => m);

        _messageBusMock.Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Content.Should().Be(trimmedContent);
        _messageRepositoryMock.Verify(x => x.AddAsync(
            It.Is<Message>(m => m.Content == trimmedContent),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldNotPublishStockCommand_WhenStockCodeIsEmpty()
    {
        var userId = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        var content = "/stock=";
        var userName = "testuser";

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = userName
        };

        var room = new Room
        {
            Id = roomId,
            Name = "General"
        };

        var dto = new SendMessageDto(content, roomId);
        var command = new SendMessageCommand(userId, dto);

        _userManagerMock.Setup(x => x.FindByIdAsync(userId.ToString()))
            .ReturnsAsync(user);

        _roomRepositoryMock.Setup(x => x.GetByIdAsync(roomId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(room);

        _messageRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Message m, CancellationToken ct) => m);

        _messageBusMock.Setup(x => x.PublishAsync(It.IsAny<string>(), It.IsAny<object>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await Assert.ThrowsAsync<ArgumentException>(() =>
           _handler.Handle(command, CancellationToken.None));
        _messageBusMock.Verify(x => x.PublishAsync(
            "stock_commands",
            It.IsAny<object>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}