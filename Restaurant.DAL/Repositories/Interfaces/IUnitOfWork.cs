namespace Restaurant.DAL.Repositories.Interfaces;

public interface IUnitOfWork
{
    IIngredientRepository Ingredients { get; }

    IUnitRepository Units { get; }

    IInventoryRepository Inventory { get; }

    Task<int> SaveChangesAsync();
}
