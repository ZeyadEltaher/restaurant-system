using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;

namespace Restaurant.BLL.Services.Interfaces;

public interface IIngredientService
{
    Task<Result<int>> CreateAsync(CreateIngredientDto dto);
    Task<Result<List<IngredientListDto>>> GetAllAsync();
    Task<Result<IngredientDetailsDto>> GetByIdAsync(int id);
    Task<Result> UpdateAsync(UpdateIngredientDto dto);
    Task<Result> SetActiveAsync(int id, bool isActive);
    Task<Result> AddUnitAsync(AddIngredientUnitDto dto);
    Task<Result<SetCurrentStockPackageResultDto>> SetCurrentStockPackageAsync(
        SetCurrentStockPackageDto dto);
}
