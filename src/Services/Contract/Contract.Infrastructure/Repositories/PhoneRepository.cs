namespace Contract.Infrastructure.Repositories;

using Contract.Application.Interfaces;
using Contract.Domain.Entities;
using Contract.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

public class PhoneRepository : IPhoneRepository
{
    private readonly ContractDbContext _context;

    public PhoneRepository(ContractDbContext context)
    {
        _context = context;
    }

    public async Task<Phone?> GetByIdAsync(Guid id)
        => await _context.Phones.FindAsync(id);

    public async Task<IEnumerable<Phone>> GetAllAsync()
        => await _context.Phones.ToListAsync();

    public async Task<IEnumerable<Phone>> GetByUserIdAsync(Guid userId)
        => await _context.Phones.Where(p => p.UserId == userId).ToListAsync();

    public async Task ClearPrimaryAsync(Guid userId)
    {
        var phones = await _context.Phones
            .Where(p => p.UserId == userId && p.IsPrimary)
            .ToListAsync();

        foreach (var phone in phones)
            phone.IsPrimary = false;
    }

    public async Task AddAsync(Phone entity)
        => await _context.Phones.AddAsync(entity);

    public void Update(Phone entity)
        => _context.Phones.Update(entity);

    public void Remove(Phone entity)
        => _context.Phones.Remove(entity);

    public async Task SaveChangesAsync()
        => await _context.SaveChangesAsync();
}
