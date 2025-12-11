using ChatApp.Application.DTOs;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ChatApp.Tests.Integration;

public class AuthControllerIntegrationTests : IClassFixture<WebApplicationFactoryFixture>
{
    private readonly HttpClient _client;

    public AuthControllerIntegrationTests(WebApplicationFactoryFixture factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_ShouldReturnToken_WhenValidRequest()
    {
        var dto = new RegisterDto(
            $"testuser_{Guid.NewGuid()}",
            $"test{Guid.NewGuid()}@example.com",
            "password123"
        );

        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.UserName.Should().Be(dto.UserName);
    }

    [Fact]
    public async Task Register_ShouldReturnBadRequest_WhenUsernameExists()
    {
        var username = $"testuser_{Guid.NewGuid()}";
        var dto1 = new RegisterDto(username, $"test1{Guid.NewGuid()}@example.com", "password123");
        var dto2 = new RegisterDto(username, $"test2{Guid.NewGuid()}@example.com", "password123");

        await _client.PostAsJsonAsync("/api/auth/register", dto1);
        var response = await _client.PostAsJsonAsync("/api/auth/register", dto2);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_ShouldReturnBadRequest_WhenEmailExists()
    {
        var email = $"test{Guid.NewGuid()}@example.com";
        var dto1 = new RegisterDto($"user1_{Guid.NewGuid()}", email, "password123");
        var dto2 = new RegisterDto($"user2_{Guid.NewGuid()}", email, "password123");

        await _client.PostAsJsonAsync("/api/auth/register", dto1);
        var response = await _client.PostAsJsonAsync("/api/auth/register", dto2);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_ShouldReturnBadRequest_WhenInvalidData()
    {
        var dto = new RegisterDto("", "", "");

        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_ShouldReturnToken_WhenValidCredentials()
    {
        var username = $"testuser_{Guid.NewGuid()}";
        var password = "password123";
        var registerDto = new RegisterDto(username, $"test{Guid.NewGuid()}@example.com", password);
        var loginDto = new LoginDto(username, password);

        await _client.PostAsJsonAsync("/api/auth/register", registerDto);
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginDto);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.UserName.Should().Be(username);
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenInvalidCredentials()
    {
        var loginDto = new LoginDto("nonexistent", "wrongpassword");

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginDto);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_ShouldReturnBadRequest_WhenInvalidData()
    {
        var loginDto = new LoginDto("", "");

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginDto);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}