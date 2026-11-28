using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<Ingredient?> GetForInventoryUpdateAsync(int ingredientId);

    Task<bool> HasOpeningStockAsync(int ingredientId);
    void AddTransaction(InventoryTransaction transaction);
}
