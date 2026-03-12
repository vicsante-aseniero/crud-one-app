namespace Identity.Application.DTOs;

public record UpdateUserDto(
    string? Username,
    string? FirstName,
    string? LastName);
