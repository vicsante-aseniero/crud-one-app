namespace Identity.Infrastructure.Repositories;

using Identity.Application.Interfaces;
using Identity.Domain.Entities;
using Identity.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class UserRepository : IUserRepository
{
    private readonly IdentityDbContext _context;

    public UserRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id)
        => await _context.Users.FindAsync(id);

    public async Task<User?> GetByEmailAsync(string email)
        => await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

    public async Task<User?> GetByUsernameAsync(string username)
        => await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

    public async Task<IEnumerable<User>> GetAllAsync()
        => await _context.Users.Where(u => u.IsActive).ToListAsync();

    public async Task AddAsync(User entity)
        => await _context.Users.AddAsync(entity);

    public void Update(User entity)
        => _context.Users.Update(entity);

    public void Remove(User entity)
        => _context.Users.Remove(entity);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}
