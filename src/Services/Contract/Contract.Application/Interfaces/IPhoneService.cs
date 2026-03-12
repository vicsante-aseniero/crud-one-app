namespace Contract.Application.Interfaces;

using Contract.Application.DTOs;

public interface IPhoneService
{
    Task<PhoneDto> CreateAsync(CreatePhoneDto request);
    Task<PhoneDto> GetByIdAsync(Guid id);
    Task<IEnumerable<PhoneDto>> GetByUserIdAsync(Guid userId);
    Task<PhoneDto> UpdateAsync(Guid id, UpdatePhoneDto request);
    Task<bool> DeleteAsync(Guid id);
}
