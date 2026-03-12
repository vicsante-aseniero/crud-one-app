namespace Identity.Application.Interfaces;

using BuildingBlocks.Common.Interfaces;
using Identity.Domain.Entities;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByUsernameAsync(string username);
}
