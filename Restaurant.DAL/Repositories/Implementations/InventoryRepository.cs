using Microsoft.EntityFrameworkCore;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Interfaces;

namespace Restaurant.DAL.Repositories.Implementations;

public class InventoryRepository : IInventoryRepository
{
    private readonly ApplicationDbContext _context;

    public InventoryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Ingredient?> GetForInventoryUpdateAsync(int ingredientId)
    {
        return await _context.Ingredients
            .Include(x => x.BaseUnit)
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.Unit)
            .Include(x => x.Units)
                .ThenInclude(x => x.Packages)
            .Include(x => x.CurrentStockPackage)
            .FirstOrDefaultAsync(x => x.Id == ingredientId);
    }

    public async Task<bool> HasOpeningStockAsync(int ingredientId)
    {
        return await _context.Ingredients
            .AnyAsync(x => x.Id == ingredientId && x.OpeningStockRecorded)
            || await _context.InventoryTransactions
                .AnyAsync(x =>
                    x.IngredientId == ingredientId &&
                    x.Type == InventoryTransactionType.OpeningStock);
    }

    public Task<bool> HasOrderLineConsumptionAsync(long orderLineId, int ingredientId)
        => _context.InventoryTransactions.AnyAsync(x => x.OrderLineId == orderLineId && x.IngredientId == ingredientId && x.Type == InventoryTransactionType.Consumption);

    public async Task<List<InventoryTransaction>> GetTransactionsAsync(
        int ingredientId,
        int take = 200)
    {
        return await _context.InventoryTransactions
            .AsNoTracking()
            .Where(x => x.IngredientId == ingredientId)
            .Include(x => x.IngredientUnit)
                .ThenInclude(x => x!.Unit)
            .Include(x => x.Ingredient)
                .ThenInclude(x => x.BaseUnit)
            .Include(x => x.PackageMovements)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .Take(Math.Clamp(take, 1, 500))
            .ToListAsync();
    }

    public void AddTransaction(InventoryTransaction transaction)
    {
        _context.InventoryTransactions.Add(transaction);
    }
}
