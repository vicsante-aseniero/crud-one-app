namespace Contract.Application.Interfaces;

using Contract.Application.DTOs;

public interface IAddressService
{
    Task<AddressDto> CreateAsync(CreateAddressDto request);
    Task<AddressDto> GetByIdAsync(Guid id);
    Task<IEnumerable<AddressDto>> GetByUserIdAsync(Guid userId);
    Task<AddressDto> UpdateAsync(Guid id, UpdateAddressDto request);
    Task<bool> DeleteAsync(Guid id);
}
