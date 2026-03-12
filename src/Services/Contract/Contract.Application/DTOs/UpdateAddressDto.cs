namespace Contract.Application.DTOs;

public record UpdateAddressDto(
    string? Street,
    string? City,
    string? State,
    string? ZipCode,
    string? Country,
    string? Type,
    bool? IsPrimary);
