namespace Contract.Application.DTOs;

public record PhoneDto(
    Guid Id,
    Guid UserId,
    string Number,
    string CountryCode,
    string Type,
    bool IsPrimary);
