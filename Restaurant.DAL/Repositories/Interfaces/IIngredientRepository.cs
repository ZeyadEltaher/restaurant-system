using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Repositories.Interfaces;

public interface IIngredientRepository
{
    void Add(Ingredient ingredient);

    Task<Ingredient?> GetByIdAsync(int id);
    Task<Ingredient?> GetForUpdateAsync(int id);
    Task<Ingredient?> GetForUnitManagementAsync(int id);
    Task<List<Ingredient>> GetAllAsync();
    Task<Ingredient?> GetDetailsByIdAsync(int id);
    Task<bool> HasOpeningStockAsync(int ingredientId);

    Task<bool> ExistsByNameAsync(string name, int? excludedId = null);
}
