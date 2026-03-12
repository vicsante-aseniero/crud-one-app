namespace Contract.Infrastructure.Repositories;

using Contract.Application.Interfaces;
using Contract.Domain.Entities;
using Contract.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class AddressRepository : IAddressRepository
{
    private readonly ContractDbContext _context;

    public AddressRepository(ContractDbContext context)
    {
        _context = context;
    }

    public async Task<Address?> GetByIdAsync(Guid id)
        => await _context.Addresses.FindAsync(id);

    public async Task<IEnumerable<Address>> GetAllAsync()
        => await _context.Addresses.ToListAsync();

    public async Task<IEnumerable<Address>> GetByUserIdAsync(Guid userId)
        => await _context.Addresses.Where(a => a.UserId == userId).ToListAsync();

    public async Task ClearPrimaryAsync(Guid userId)
    {
        var addresses = await _context.Addresses
            .Where(a => a.UserId == userId && a.IsPrimary)
            .ToListAsync();

        foreach (var addr in addresses)
            addr.IsPrimary = false;
    }

    public async Task AddAsync(Address entity)
        => await _context.Addresses.AddAsync(entity);

    public void Update(Address entity)
        => _context.Addresses.Update(entity);

    public void Remove(Address entity)
        => _context.Addresses.Remove(entity);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}
