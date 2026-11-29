using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<Ingredient?> GetForInventoryUpdateAsync(int ingredientId);

    Task<bool> HasOpeningStockAsync(int ingredientId);
    Task<bool> HasOrderLineConsumptionAsync(long orderLineId, int ingredientId);
    Task<List<InventoryTransaction>> GetTransactionsAsync(int ingredientId, int take = 200);
    void AddTransaction(InventoryTransaction transaction);
}
