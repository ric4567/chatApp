using ChatApp.Application.DTOs;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ChatApp.Tests.Integration;

public class RoomsControllerIntegrationTests : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactoryFixture _factory;

    public RoomsControllerIntegrationTests(WebApplicationFactoryFixture factory)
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

    [Fact]
    public async Task GetRooms_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        var response = await _client.GetAsync("/api/rooms");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetRooms_ShouldReturnRooms_WhenAuthenticated()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);

        var response = await client.GetAsync("/api/rooms");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var rooms = await response.Content.ReadFromJsonAsync<List<RoomDto>>();
        rooms.Should().NotBeNull();
    }

    [Fact]
    public async Task GetRoomById_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        var response = await _client.GetAsync($"/api/rooms/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetRoomById_ShouldReturnNotFound_WhenRoomDoesNotExist()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);

        var response = await client.GetAsync($"/api/rooms/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetRoomById_ShouldReturnRoom_WhenRoomExists()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var roomDto = new CreateRoomDto($"Room_{Guid.NewGuid()}", "Test room");
        var createResponse = await client.PostAsJsonAsync("/api/rooms", roomDto);
        var createdRoom = await createResponse.Content.ReadFromJsonAsync<RoomDto>();

        var response = await client.GetAsync($"/api/rooms/{createdRoom!.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var room = await response.Content.ReadFromJsonAsync<RoomDto>();
        room.Should().NotBeNull();
        room!.Id.Should().Be(createdRoom.Id);
        room.Name.Should().Be(roomDto.Name);
    }

    [Fact]
    public async Task CreateRoom_ShouldReturnUnauthorized_WhenNotAuthenticated()
    {
        var dto = new CreateRoomDto("Test Room", "Description");

        var response = await _client.PostAsJsonAsync("/api/rooms", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateRoom_ShouldCreateRoom_WhenValidRequest()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var dto = new CreateRoomDto($"Room_{Guid.NewGuid()}", "Test room description");

        var response = await client.PostAsJsonAsync("/api/rooms", dto);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var room = await response.Content.ReadFromJsonAsync<RoomDto>();
        room.Should().NotBeNull();
        room!.Name.Should().Be(dto.Name);
        room.Description.Should().Be(dto.Description);
    }

    [Fact]
    public async Task CreateRoom_ShouldReturnBadRequest_WhenInvalidData()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var dto = new CreateRoomDto("", "");

        var response = await client.PostAsJsonAsync("/api/rooms", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateRoom_ShouldReturnBadRequest_WhenRoomNameExists()
    {
        var token = await GetAuthTokenAsync();
        var client = CreateAuthenticatedClient(token);
        var roomName = $"Room_{Guid.NewGuid()}";
        var dto1 = new CreateRoomDto(roomName, "Description 1");
        var dto2 = new CreateRoomDto(roomName, "Description 2");

        await client.PostAsJsonAsync("/api/rooms", dto1);
        var response = await client.PostAsJsonAsync("/api/rooms", dto2);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}