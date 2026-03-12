namespace Contract.Application.Interfaces;

using BuildingBlocks.Common.Interfaces;
using Contract.Domain.Entities;

public interface IAddressRepository : IRepository<Address>
{
    Task<IEnumerable<Address>> GetByUserIdAsync(Guid userId);
    Task ClearPrimaryAsync(Guid userId);
}
