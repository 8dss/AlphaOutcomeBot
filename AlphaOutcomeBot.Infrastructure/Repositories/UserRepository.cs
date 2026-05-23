using AlphaOutcomeBot.Core.Entities;
using AlphaOutcomeBot.Core.Interfaces.Repositories;
using AlphaOutcomeBot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AlphaOutcomeBot.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(long id)
        => await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

    public async Task<User> CreateAsync(User user)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return user;
    }

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ExistsAsync(long id)
        => await _context.Users.AnyAsync(u => u.Id == id);
}