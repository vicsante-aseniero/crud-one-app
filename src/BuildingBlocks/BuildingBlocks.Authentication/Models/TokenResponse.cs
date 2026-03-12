namespace BuildingBlocks.Authentication.Models;

public record TokenResponse(
    string Token,
    string RefreshToken,
    DateTime Expiration);
