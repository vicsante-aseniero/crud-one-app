namespace Contract.Application.DTOs;

public record UpdatePhoneDto(
    string? Number,
    string? CountryCode,
    string? Type,
    bool? IsPrimary);
