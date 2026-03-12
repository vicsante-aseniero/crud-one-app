namespace Identity.UnitTests.Helpers;

using BuildingBlocks.Authentication.Services;
using FluentAssertions;
using Xunit;

public class PasswordHelperTests
{
    private readonly PasswordService _passwordService = new();

    [Fact]
    public void CreatePasswordHash_GeneratesNonEmptyHashAndSalt()
    {
        // Act
        _passwordService.CreatePasswordHash("TestPassword123",
            out byte[] hash, out byte[] salt);

        // Assert
        hash.Should().NotBeEmpty();
        salt.Should().NotBeEmpty();
    }

    [Fact]
    public void VerifyPasswordHash_WithCorrectPassword_ReturnsTrue()
    {
        // Arrange
        _passwordService.CreatePasswordHash("TestPassword123",
            out byte[] hash, out byte[] salt);

        // Act
        var result = _passwordService.VerifyPasswordHash(
            "TestPassword123", hash, salt);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPasswordHash_WithIncorrectPassword_ReturnsFalse()
    {
        // Arrange
        _passwordService.CreatePasswordHash("TestPassword123",
            out byte[] hash, out byte[] salt);

        // Act
        var result = _passwordService.VerifyPasswordHash(
            "WrongPassword", hash, salt);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void CreatePasswordHash_DifferentPasswords_ProduceDifferentHashes()
    {
        // Act
        _passwordService.CreatePasswordHash("Password1",
            out byte[] hash1, out _);
        _passwordService.CreatePasswordHash("Password2",
            out byte[] hash2, out _);

        // Assert
        hash1.Should().NotEqual(hash2);
    }

    [Fact]
    public void CreatePasswordHash_SamePassword_ProducesDifferentSalts()
    {
        // Act
        _passwordService.CreatePasswordHash("SamePassword",
            out _, out byte[] salt1);
        _passwordService.CreatePasswordHash("SamePassword",
            out _, out byte[] salt2);

        // Assert — different salts each time (random)
        salt1.Should().NotEqual(salt2);
    }
}
