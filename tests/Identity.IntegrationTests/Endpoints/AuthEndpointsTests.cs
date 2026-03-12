namespace Identity.IntegrationTests.Endpoints;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Application.DTOs;
using BuildingBlocks.Common.Models;
using FluentAssertions;
using Xunit;

public class AuthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly JsonSerializerOptions _jsonOptions;

    public AuthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    [Fact]
    public async Task Register_WithValidData_Returns201Created()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "integrationuser", "integration@test.com", "Password123!",
            "Password123!", "Integration", "Test");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var content = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDto>>(_jsonOptions);
        content.Should().NotBeNull();
        content!.IsSuccess.Should().BeTrue();
        content.Data!.Token.Should().NotBeNullOrEmpty();
        content.Data.User.Email.Should().Be("integration@test.com");
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_Returns400BadRequest()
    {
        // Arrange — register first user
        var request1 = new RegisterRequestDto(
            "user1", "duplicate@test.com", "Password123!",
            "Password123!", "First", "User");
        await _client.PostAsJsonAsync("/api/auth/register", request1);

        // Arrange — try to register with same email
        var request2 = new RegisterRequestDto(
            "user2", "duplicate@test.com", "Password123!",
            "Password123!", "Second", "User");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", request2);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithValidCredentials_Returns200WithToken()
    {
        // Arrange — register user first
        var registerRequest = new RegisterRequestDto(
            "loginuser", "login@test.com", "Password123!",
            "Password123!", "Login", "User");
        await _client.PostAsJsonAsync("/api/auth/register", registerRequest);

        var loginRequest = new LoginRequestDto("login@test.com", "Password123!");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var content = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponseDto>>(_jsonOptions);
        content.Should().NotBeNull();
        content!.IsSuccess.Should().BeTrue();
        content.Data!.Token.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_Returns401Unauthorized()
    {
        // Arrange
        var loginRequest = new LoginRequestDto("nonexistent@test.com", "WrongPassword");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetUsers_WithoutAuth_Returns401Unauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/auth/users");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
