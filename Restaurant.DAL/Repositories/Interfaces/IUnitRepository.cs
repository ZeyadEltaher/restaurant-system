using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Repositories.Interfaces;

public interface IUnitRepository
{
    void Add(Unit unit);

    Task<Unit?> GetByIdAsync(int id);

    Task<List<Unit>> GetAllAsync();

    Task<bool> ExistsByNameAsync(string name);

    Task<bool> ExistsBySymbolAsync(string symbol);
}
