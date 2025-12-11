using ChatApp.Application.DTOs;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ChatApp.Tests.Integration;

public class MessagesControllerIntegrationTests : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactoryFixture _factory;

    public MessagesControllerIntegrationTests(WebApplicationFactoryFixture factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> GetAuthTokenAsync(string username = null!)
    {
        username ??= $"testuser_{Guid.NewGuid()}";
        var password = "password123";
        var registerDto = new RegisterDto(username, $"test{Guid.NewGuid()}@example.com", password);

        var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", registerDto);
        var authResult = await registerResponse.Content.ReadFromJsonAsync<AuthResponseDto>();
        return authResult!.Token;
    }

    private HttpClient CreateAuthenticatedClient(string token)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
        return client;
    }

    private async Task<Guid> CreateRoomAsync(HttpClient client)
    {
        var roomDto = new CreateRoomDto($"Room_{Guid.NewGuid()}", "Test room");
        var response = await client.PostAsJsonAsync("/api/rooms", roomDto);
        var room = await response.Content.ReadFromJsonAsync<RoomDto>();
        return room!.Id;
    }

    [Fact]
    public async Task GetMessages_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        var response = await _client.GetAsync("/api/messages?roomId=" + Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetMessages_ShouldReturnBadRequest_WhenRoomIdIsEmpty()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/api/messages?roomId=" + Guid.Empty);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetMessages_ShouldReturnMessages_WhenValidRequest()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var roomId = await CreateRoomAsync(client);

        var response = await client.GetAsync($"/api/messages?roomId={roomId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var messages = await response.Content.ReadFromJsonAsync<List<MessageDto>>();
        messages.Should().NotBeNull();
        messages!.Should().BeEmpty();
    }

    [Fact]
    public async Task SendMessage_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        var dto = new SendMessageDto("Hello", Guid.NewGuid());

        var response = await _client.PostAsJsonAsync("/api/messages", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SendMessage_ShouldCreateMessage_WhenValidRequest()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var roomId = await CreateRoomAsync(client);
        var dto = new SendMessageDto("Hello, world!", roomId);

        var response = await client.PostAsJsonAsync("/api/messages", dto);

        //response.StatusCode.Should().Be(HttpStatusCode.OK);
        var message = await response.Content.ReadFromJsonAsync<MessageDto>();
        message.Should().NotBeNull();
        message!.Content.Should().Be("Hello, world!");
        message.RoomId.Should().Be(roomId);
        message.IsBotMessage.Should().BeFalse();
    }

    [Fact]
    public async Task SendMessage_ShouldReturnAccepted_WhenStockCommand()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var roomId = await CreateRoomAsync(client);
        var dto = new SendMessageDto("/stock=msft.us", roomId);

        var response = await client.PostAsJsonAsync("/api/messages", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task SendMessage_ShouldReturnBadRequest_WhenInvalidData()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var dto = new SendMessageDto("", Guid.Empty);

        var response = await client.PostAsJsonAsync("/api/messages", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SendMessage_ShouldReturnBadRequest_WhenRoomNotFound()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var dto = new SendMessageDto("Hello", Guid.NewGuid());

        var response = await client.PostAsJsonAsync("/api/messages", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}