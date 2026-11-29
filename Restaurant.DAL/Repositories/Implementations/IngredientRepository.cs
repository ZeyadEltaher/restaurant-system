using Microsoft.EntityFrameworkCore;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Interfaces;

namespace Restaurant.DAL.Repositories.Implementations;

public class IngredientRepository : IIngredientRepository
{
    private readonly ApplicationDbContext _context;

    public IngredientRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public void Add(Ingredient ingredient)
    {
        _context.Ingredients.Add(ingredient);
    }

    public async Task<Ingredient?> GetByIdAsync(int id)
    {
        return await _context.Ingredients
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<Ingredient?> GetForUpdateAsync(int id)
    {
        return await _context.Ingredients
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<Ingredient?> GetForUnitManagementAsync(int id)
    {
        return await _context.Ingredients
            .Include(x => x.BaseUnit)
            .Include(x => x.Units)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<Ingredient>> GetAllAsync()
    {
        return await _context.Ingredients
            .AsNoTracking()
            .Include(x => x.BaseUnit)
            .Include(x => x.StockBalance)
            .OrderBy(x => x.Name)
            .ToListAsync();
    }

    public async Task<Ingredient?> GetDetailsByIdAsync(int id)
    {
        return await _context.Ingredients
            .AsNoTracking()
            .Include(x => x.BaseUnit)
            .Include(x => x.Units)
                .ThenInclude(x => x.Unit)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.Packages)
            .Include(x => x.CurrentStockPackage)
            .Include(x => x.StockBalance)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<bool> HasOpeningStockAsync(int ingredientId)
    {
        return await _context.InventoryTransactions
            .AnyAsync(x =>
                x.IngredientId == ingredientId &&
                x.Type == InventoryTransactionType.OpeningStock);
    }

    public async Task<bool> ExistsByNameAsync(string name, int? excludedId = null)
    {
        var normalizedName = name.Trim().ToLower();

        return await _context.Ingredients
            .AnyAsync(x =>
                x.Name.ToLower() == normalizedName &&
                (!excludedId.HasValue || x.Id != excludedId.Value));
    }
}
