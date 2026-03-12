namespace Contract.Application.Services;

using Contract.Application.DTOs;
using Contract.Application.Interfaces;
using Contract.Domain.Entities;
using Contract.Domain.Enums;
using BuildingBlocks.Common.Exceptions;

public class PhoneService : IPhoneService
{
    private readonly IPhoneRepository _phoneRepository;

    public PhoneService(IPhoneRepository phoneRepository)
    {
        _phoneRepository = phoneRepository;
    }

    public async Task<PhoneDto> CreateAsync(CreatePhoneDto request)
    {
        var phone = new Phone
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Number = request.Number,
            CountryCode = request.CountryCode,
            Type = Enum.Parse<PhoneType>(request.Type, ignoreCase: true),
            IsPrimary = request.IsPrimary,
            CreatedAt = DateTime.UtcNow
        };

        // If this is set as primary, clear other primary phones for this user
        if (phone.IsPrimary)
            await _phoneRepository.ClearPrimaryAsync(phone.UserId);

        await _phoneRepository.AddAsync(phone);
        await _phoneRepository.SaveChangesAsync();

        return MapToDto(phone);
    }

    public async Task<PhoneDto> GetByIdAsync(Guid id)
    {
        var phone = await _phoneRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Phone with ID {id} not found.");
        return MapToDto(phone);
    }

    public async Task<IEnumerable<PhoneDto>> GetByUserIdAsync(Guid userId)
    {
        var phones = await _phoneRepository.GetByUserIdAsync(userId);
        return phones.Select(MapToDto);
    }

    public async Task<PhoneDto> UpdateAsync(Guid id, UpdatePhoneDto request)
    {
        var phone = await _phoneRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Phone with ID {id} not found.");

        phone.Number = request.Number ?? phone.Number;
        phone.CountryCode = request.CountryCode ?? phone.CountryCode;

        if (request.Type is not null)
            phone.Type = Enum.Parse<PhoneType>(request.Type, ignoreCase: true);

        if (request.IsPrimary.HasValue && request.IsPrimary.Value)
            await _phoneRepository.ClearPrimaryAsync(phone.UserId);

        phone.IsPrimary = request.IsPrimary ?? phone.IsPrimary;
        phone.UpdatedAt = DateTime.UtcNow;

        _phoneRepository.Update(phone);
        await _phoneRepository.SaveChangesAsync();

        return MapToDto(phone);
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var phone = await _phoneRepository.GetByIdAsync(id)
            ?? throw new NotFoundException($"Phone with ID {id} not found.");

        _phoneRepository.Remove(phone);
        await _phoneRepository.SaveChangesAsync();

        return true;
    }

    private static PhoneDto MapToDto(Phone p) => new(
        p.Id, p.UserId, p.Number, p.CountryCode,
        p.Type.ToString(), p.IsPrimary);
}
