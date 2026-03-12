namespace Identity.Application.DTOs;

public record RegisterRequestDto(
    string Username,
    string Email,
    string Password,
    string ConfirmPassword,
    string FirstName,
    string LastName);
