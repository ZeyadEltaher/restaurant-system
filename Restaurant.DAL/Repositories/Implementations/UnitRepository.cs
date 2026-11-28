using Microsoft.EntityFrameworkCore;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Interfaces;

namespace Restaurant.DAL.Repositories.Implementations;

public class UnitRepository : IUnitRepository
{
    private readonly ApplicationDbContext _context;

    public UnitRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public void Add(Unit unit)
    {
        _context.Units.Add(unit);
    }

    public async Task<Unit?> GetByIdAsync(int id)
    {
        return await _context.Units
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<Unit>> GetAllAsync()
    {
        return await _context.Units
            .AsNoTracking()
            .OrderBy(x => x.Dimension)
            .ThenBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<bool> ExistsByNameAsync(string name)
    {
        var normalizedName = name.Trim().ToLower();

        return await _context.Units
            .AnyAsync(x => x.Name.ToLower() == normalizedName);
    }

    public async Task<bool> ExistsBySymbolAsync(string symbol)
    {
        var normalizedSymbol = symbol.Trim().ToLower();

        return await _context.Units
            .AnyAsync(x => x.Symbol.ToLower() == normalizedSymbol);
    }
}
