namespace Identity.UnitTests.Services;

using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Application.Services;
using Identity.Domain.Entities;
using Identity.Domain.Enums;
using BuildingBlocks.Authentication.Handlers;
using BuildingBlocks.Authentication.Models;
using BuildingBlocks.Authentication.Services;
using BuildingBlocks.Common.Exceptions;
using Microsoft.Extensions.Options;
using Moq;
using FluentAssertions;
using Xunit;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock;
    private readonly Mock<IPasswordService> _passwordServiceMock;
    private readonly JwtTokenHandler _jwtTokenHandler;
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        _userRepoMock = new Mock<IUserRepository>();
        _passwordServiceMock = new Mock<IPasswordService>();

        var jwtSettings = Options.Create(new JwtSettings
        {
            SecretKey = "SuperSecretTestKey12345678901234567890!",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpirationInMinutes = 60
        });
        _jwtTokenHandler = new JwtTokenHandler(jwtSettings);

        _authService = new AuthService(
            _userRepoMock.Object,
            _passwordServiceMock.Object,
            _jwtTokenHandler);
    }

    [Fact]
    public async Task RegisterAsync_WithValidRequest_ReturnsLoginResponse()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "testuser", "test@example.com", "Password123!",
            "Password123!", "John", "Doe");

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);
        _userRepoMock.Setup(r => r.GetByUsernameAsync(request.Username))
            .ReturnsAsync((User?)null);

        _passwordServiceMock.Setup(p => p.CreatePasswordHash(
            request.Password, out It.Ref<byte[]>.IsAny, out It.Ref<byte[]>.IsAny));

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.User.Email.Should().Be("test@example.com");
        result.User.Username.Should().Be("testuser");
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>()), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ThrowsBadRequestException()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "testuser", "existing@example.com", "Password123!",
            "Password123!", "John", "Doe");

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email))
            .ReturnsAsync(new User { Email = request.Email });

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(
            () => _authService.RegisterAsync(request));
    }

    [Fact]
    public async Task RegisterAsync_WithMismatchedPasswords_ThrowsBadRequestException()
    {
        // Arrange
        var request = new RegisterRequestDto(
            "testuser", "test@example.com", "Password123!",
            "DifferentPassword!", "John", "Doe");

        _userRepoMock.Setup(r => r.GetByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);
        _userRepoMock.Setup(r => r.GetByUsernameAsync(request.Username))
            .ReturnsAsync((User?)null);

        // Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(
            () => _authService.RegisterAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsToken()
    {
        // Arrange
        var passwordHash = new byte[] { 1, 2, 3 };
        var passwordSalt = new byte[] { 4, 5, 6 };

        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "John",
            LastName = "Doe",
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            IsActive = true,
            Role = UserRole.User
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("test@example.com"))
            .ReturnsAsync(user);

        _passwordServiceMock.Setup(p => p.VerifyPasswordHash(
            "Password123!", passwordHash, passwordSalt))
            .Returns(true);

        var request = new LoginRequestDto("test@example.com", "Password123!");

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.User.Email.Should().Be(user.Email);
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ThrowsUnauthorizedException()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            PasswordHash = new byte[] { 1, 2, 3 },
            PasswordSalt = new byte[] { 4, 5, 6 },
            IsActive = true
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("test@example.com"))
            .ReturnsAsync(user);

        _passwordServiceMock.Setup(p => p.VerifyPasswordHash(
            "WrongPassword", user.PasswordHash, user.PasswordSalt))
            .Returns(false);

        var request = new LoginRequestDto("test@example.com", "WrongPassword");

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithDeactivatedUser_ThrowsUnauthorizedException()
    {
        // Arrange
        var user = new User
        {
            Email = "test@example.com",
            IsActive = false
        };

        _userRepoMock.Setup(r => r.GetByEmailAsync("test@example.com"))
            .ReturnsAsync(user);

        var request = new LoginRequestDto("test@example.com", "Password123!");

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task LoginAsync_WithNonExistentUser_ThrowsNotFoundException()
    {
        // Arrange
        _userRepoMock.Setup(r => r.GetByEmailAsync("nonexistent@example.com"))
            .ReturnsAsync((User?)null);

        var request = new LoginRequestDto("nonexistent@example.com", "Password123!");

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _authService.LoginAsync(request));
    }

    [Fact]
    public async Task GetUserByIdAsync_WithExistingId_ReturnsUserDto()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Username = "testuser",
            Email = "test@example.com",
            FirstName = "John",
            LastName = "Doe",
            Role = UserRole.User,
            IsActive = true
        };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await _authService.GetUserByIdAsync(userId);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(userId);
        result.Email.Should().Be("test@example.com");
    }

    [Fact]
    public async Task GetUserByIdAsync_WithNonExistentId_ThrowsNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userRepoMock.Setup(r => r.GetByIdAsync(userId))
            .ReturnsAsync((User?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => _authService.GetUserByIdAsync(userId));
    }

    [Fact]
    public async Task DeleteUserAsync_SoftDeletesUser()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var user = new User { Id = userId, IsActive = true };

        _userRepoMock.Setup(r => r.GetByIdAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await _authService.DeleteUserAsync(userId);

        // Assert
        result.Should().BeTrue();
        user.IsActive.Should().BeFalse();
        _userRepoMock.Verify(r => r.Update(user), Times.Once);
        _userRepoMock.Verify(r => r.SaveChangesAsync(), Times.Once);
    }
}
