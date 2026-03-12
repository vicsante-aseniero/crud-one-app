namespace Contract.Application.Interfaces;

using BuildingBlocks.Common.Interfaces;
using Contract.Domain.Entities;

public interface IPhoneRepository : IRepository<Phone>
{
    Task<IEnumerable<Phone>> GetByUserIdAsync(Guid userId);
    Task ClearPrimaryAsync(Guid userId);
}
