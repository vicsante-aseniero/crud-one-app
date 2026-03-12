namespace Identity.Application.DTOs;

public record LoginResponseDto(
    string Token,
    string RefreshToken,
    DateTime Expiration,
    UserDto User);
