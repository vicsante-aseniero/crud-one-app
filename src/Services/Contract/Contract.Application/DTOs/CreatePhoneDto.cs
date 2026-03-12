namespace Contract.Application.DTOs;

public record CreatePhoneDto(
    Guid UserId,
    string Number,
    string CountryCode,
    string Type,
    bool IsPrimary);
