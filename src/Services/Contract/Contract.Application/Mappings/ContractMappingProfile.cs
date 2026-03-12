namespace Contract.Application.Mappings;

using Contract.Application.DTOs;
using Contract.Domain.Entities;

/// <summary>
/// Manual mapping utilities for Contract entities.
/// Using static methods instead of AutoMapper for simplicity and performance.
/// </summary>
public static class ContractMappingProfile
{
    public static AddressDto ToDto(Address address) => new(
        Id: address.Id,
        UserId: address.UserId,
        Street: address.Street,
        City: address.City,
        State: address.State,
        ZipCode: address.ZipCode,
        Country: address.Country,
        Type: address.Type.ToString(),
        IsPrimary: address.IsPrimary);

    public static PhoneDto ToDto(Phone phone) => new(
        Id: phone.Id,
        UserId: phone.UserId,
        Number: phone.Number,
        CountryCode: phone.CountryCode,
        Type: phone.Type.ToString(),
        IsPrimary: phone.IsPrimary);

    public static IEnumerable<AddressDto> ToDtoList(IEnumerable<Address> addresses)
        => addresses.Select(ToDto);

    public static IEnumerable<PhoneDto> ToDtoList(IEnumerable<Phone> phones)
        => phones.Select(ToDto);
}
