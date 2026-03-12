namespace Contract.Application.DTOs;

public record AddressDto(
    Guid Id,
    Guid UserId,
    string Street,
    string City,
    string State,
    string ZipCode,
    string Country,
    string Type,
    bool IsPrimary);
