using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Mappings;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Interfaces;

namespace Restaurant.BLL.Services.Implementations;

public class UnitService : IUnitService
{
    private readonly IUnitOfWork _unitOfWork;

    public UnitService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<int>> CreateAsync(CreateUnitDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<int>.Failure("Unit name is required.");

        if (string.IsNullOrWhiteSpace(dto.Symbol))
            return Result<int>.Failure("Unit symbol is required.");

        var name = dto.Name.Trim();
        var symbol = dto.Symbol.Trim();

        if (name.Length > 100)
            return Result<int>.Failure(
                "Unit name cannot exceed 100 characters.");

        if (symbol.Length > 20)
            return Result<int>.Failure(
                "Unit symbol cannot exceed 20 characters.");

        var nameExists = await _unitOfWork.Units
            .ExistsByNameAsync(name);

        if (nameExists)
            return Result<int>.Failure("Unit name already exists.");

        var symbolExists = await _unitOfWork.Units
            .ExistsBySymbolAsync(symbol);

        if (symbolExists)
            return Result<int>.Failure("Unit symbol already exists.");

        var unit = new Unit
        {
            Name = name,
            Symbol = symbol,
            Dimension = null,
            IsSystem = false
        };

        _unitOfWork.Units.Add(unit);

        await _unitOfWork.SaveChangesAsync();

        return Result<int>.Success(
            unit.Id,
            "Unit created successfully.");
    }

    public async Task<Result<List<UnitListDto>>> GetAllAsync()
    {
        var units = await _unitOfWork.Units.GetAllAsync();

        var result = units
            .Select(UnitMapper.ToListDto)
            .ToList();

        return Result<List<UnitListDto>>.Success(result);
    }

    public async Task<Result<UnitDetailsDto>> GetByIdAsync(int id)
    {
        if (id <= 0)
            return Result<UnitDetailsDto>.Failure("Invalid unit ID.");

        var unit = await _unitOfWork.Units.GetByIdAsync(id);

        if (unit is null)
            return Result<UnitDetailsDto>.Failure("Unit was not found.");

        var result = UnitMapper.ToDetailsDto(unit);

        return Result<UnitDetailsDto>.Success(result);
    }
}
