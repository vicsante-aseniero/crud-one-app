namespace Contract.Application.Services;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using Contract.Domain.Entities;
using Contract.Domain.Enums;
using BuildingBlocks.Common.Exceptions;

public class AddressService : IAddressService
{
    private readonly IAddressRepository _addressRepository;

    public AddressService(IAddressRepository addressRepository)
    {
        _addressRepository = addressRepository;
    }

    public async Task<AddressDto> CreateAsync(CreateAddressDto request)
    {
        var address = new Address
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Street = request.Street,
            City = request.City,
            State = request.State,
            ZipCode = request.ZipCode,
            Country = request.Country,
            Type = Enum.Parse<AddressType>(request.Type, ignoreCase: true),
            IsPrimary = request.IsPrimary,
            CreatedAt = DateTime.UtcNow
        };

        // If this is set as primary, clear other primary addresses for this user
        if (address.IsPrimary)
            await _addressRepository.ClearPrimaryAsync(address.UserId);

        await _addressRepository.AddAsync(address);
        await _addressRepository.SaveChangesAsync();

        return MapToDto(address);
    }

    public async Task<AddressDto> GetByIdAsync(Guid id)
    {
        var address = await _addressRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Address with ID {id} not found.");
        return MapToDto(address);
    }

    public async Task<IEnumerable<AddressDto>> GetByUserIdAsync(Guid userId)
    {
        var addresses = await _addressRepository.GetByUserIdAsync(userId);
        return addresses.Select(MapToDto);
    }

    public async Task<AddressDto> UpdateAsync(Guid id, UpdateAddressDto request)
    {
        var address = await _addressRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Address with ID {id} not found.");

        address.Street = request.Street ?? address.Street;
        address.City = request.City ?? address.City;
        address.State = request.State ?? address.State;
        address.ZipCode = request.ZipCode ?? address.ZipCode;
        address.Country = request.Country ?? address.Country;

        if (request.Type is not null)
            address.Type = Enum.Parse<AddressType>(request.Type, ignoreCase: true);

        if (request.IsPrimary.HasValue && request.IsPrimary.Value)
            await _addressRepository.ClearPrimaryAsync(address.UserId);

        address.IsPrimary = request.IsPrimary ?? address.IsPrimary;
        address.UpdatedAt = DateTime.UtcNow;

        _addressRepository.Update(address);
        await _addressRepository.SaveChangesAsync();

        return MapToDto(address);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var address = await _addressRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Address with ID {id} not found.");

        _addressRepository.Remove(address);
        await _addressRepository.SaveChangesAsync();

        return true;
    }

    private static AddressDto MapToDto(Address a) => new(
        a.Id, a.UserId, a.Street, a.City, a.State,
        a.ZipCode, a.Country, a.Type.ToString(), a.IsPrimary);
}
