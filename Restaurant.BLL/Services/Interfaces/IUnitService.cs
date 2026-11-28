using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;

namespace Restaurant.BLL.Services.Interfaces;

public interface IUnitService
{
    Task<Result<int>> CreateAsync(CreateUnitDto dto);

    Task<Result<List<UnitListDto>>> GetAllAsync();

    Task<Result<UnitDetailsDto>> GetByIdAsync(int id);
}
