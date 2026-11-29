using Restaurant.DAL.Context;
using Restaurant.DAL.Repositories.Interfaces;

namespace Restaurant.DAL.Repositories.Implementations;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public IIngredientRepository Ingredients { get; }

    public IUnitRepository Units { get; }

    public IInventoryRepository Inventory { get; }

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;

        Ingredients = new IngredientRepository(_context);
        Units = new UnitRepository(_context);
        Inventory = new InventoryRepository(_context);
    }

    public async Task<int> SaveChangesAsync()
    {
        try
        {
            return await _context.SaveChangesAsync();
        }
        finally
        {
            _context.ChangeTracker.Clear();
        }
    }
}
