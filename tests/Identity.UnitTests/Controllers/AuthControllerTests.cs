namespace Identity.UnitTests.Controllers;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Api.Controllers;
using BuildingBlocks.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FluentAssertions;
using Xunit;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authServiceMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _controller = new AuthController(_authServiceMock.Object);
    }

    [Fact]
    public async Task Register_WithValidRequest_ReturnsCreatedResult()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "testuser", "test@example.com", "Password123!",
            "Password123!", "John", "Doe");

        var userDto = new UserDto(Guid.NewGuid(), "testuser", "test@example.com",
            "John", "Doe", "User", true);

        var loginResponse = new LoginResponseDto(
            "jwt-token", "refresh-token", DateTime.UtcNow.AddHours(1), userDto);

        _authServiceMock.Setup(s => s.RegisterAsync(request))
            .ReturnsAsync(loginResponse);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var createdResult = result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        var apiResponse = createdResult.Value.Should().BeOfType<ApiResponse<LoginResponseDto>>().Subject;
        apiResponse.IsSuccess.Should().BeTrue();
        apiResponse.Data!.Token.Should().Be("jwt-token");
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOkResult()
    {
        // Arrange
        var request = new LoginRequestDto("test@example.com", "Password123!");

        var userDto = new UserDto(Guid.NewGuid(), "testuser", "test@example.com",
            "John", "Doe", "User", true);

        var loginResponse = new LoginResponseDto(
            "jwt-token", "refresh-token", DateTime.UtcNow.AddHours(1), userDto);

        _authServiceMock.Setup(s => s.LoginAsync(request))
            .ReturnsAsync(loginResponse);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<LoginResponseDto>>().Subject;
        apiResponse.IsSuccess.Should().BeTrue();
        apiResponse.Data!.User.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetUser_WithExistingId_ReturnsOkResult()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var userDto = new UserDto(userId, "testuser", "test@example.com",
            "John", "Doe", "User", true);

        _authServiceMock.Setup(s => s.GetUserByIdAsync(userId))
            .ReturnsAsync(userDto);

        // Act
        var result = await _controller.GetUser(userId);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<UserDto>>().Subject;
        apiResponse.Data!.Id.Should().Be(userId);
    }
}
