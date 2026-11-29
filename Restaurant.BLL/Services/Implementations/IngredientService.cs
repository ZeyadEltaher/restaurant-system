using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Mappings;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Repositories.Interfaces;
using Restaurant.DAL.Entities;

namespace Restaurant.BLL.Services.Implementations;

public class IngredientService : IIngredientService
{
    private readonly IUnitOfWork _unitOfWork;

    public IngredientService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }
    
    public async Task<Result<List<IngredientListDto>>> GetAllAsync()
    {
        var ingredients = await _unitOfWork.Ingredients.GetAllAsync();

        var result = ingredients
            .Select(IngredientMapper.ToListDto)
            .ToList();

        return Result<List<IngredientListDto>>.Success(result);
    }

    public async Task<Result<int>> CreateAsync(CreateIngredientDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result<int>.Failure("Ingredient name is required.");

        var name = dto.Name.Trim();

        if (name.Length > 150)
            return Result<int>.Failure("Ingredient name cannot exceed 150 characters.");

        var nameExists = await _unitOfWork.Ingredients
            .ExistsByNameAsync(name);

        if (nameExists)
            return Result<int>.Failure("Ingredient name already exists.");

        var unit = await _unitOfWork.Units
            .GetByIdAsync(dto.BaseUnitId);

        if (unit is null)
            return Result<int>.Failure("Base unit was not found.");

        if (!unit.IsSystem || unit.Dimension is null)
            return Result<int>.Failure("Base unit must be a standard system unit.");

        var now = DateTime.UtcNow;

        var ingredient = new Ingredient
        {
            Name = name,
            BaseUnitId = unit.Id,
            IsActive = true,
            CreatedAtUtc = now,
            Units =
            {
                new IngredientUnit
                {
                    UnitId = unit.Id,
                    ConversionFactor = InventoryPrecision.QuantityScale,
                    IsPackaging = false,
                    StockBalance = new IngredientStockBalance
                    {
                        Quantity = 0,
                        UnassignedQuantity = 0,
                        InventoryValue = 0,
                        UpdatedAtUtc = now
                    }
                }
            },
            StockBalance = new StockBalance
            {
                Quantity = 0,
                InventoryValue = 0,
                UpdatedAtUtc = now
            }
        };

        _unitOfWork.Ingredients.Add(ingredient);

        await _unitOfWork.SaveChangesAsync();

        return Result<int>.Success(
            ingredient.Id,
            "Ingredient created successfully.");
    }

    public async Task<Result<IngredientDetailsDto>> GetByIdAsync(int id)
    {
        if (id <= 0)
            return Result<IngredientDetailsDto>.Failure(
                "Invalid ingredient ID.");

        var ingredient = await _unitOfWork.Ingredients
            .GetDetailsByIdAsync(id);

        if (ingredient is null)
            return Result<IngredientDetailsDto>.Failure(
                "Ingredient was not found.");

        var result = IngredientMapper.ToDetailsDto(ingredient);
        result.HasOpeningStock =
            await _unitOfWork.Ingredients.HasOpeningStockAsync(id);

        return Result<IngredientDetailsDto>.Success(result);
    }

    public async Task<Result<SetCurrentStockPackageResultDto>>
        SetCurrentStockPackageAsync(SetCurrentStockPackageDto dto)
    {
        if (dto.IngredientId <= 0)
            return Result<SetCurrentStockPackageResultDto>.Failure(
                "Invalid ingredient ID.");

        if (dto.StockPackageId <= 0)
            return Result<SetCurrentStockPackageResultDto>.Failure(
                "Invalid stock package ID.");

        var ingredient = await _unitOfWork.Inventory
            .GetForInventoryUpdateAsync(dto.IngredientId);

        if (ingredient is null)
            return Result<SetCurrentStockPackageResultDto>.Failure(
                "Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result<SetCurrentStockPackageResultDto>.Failure(
                "Cannot change the stock source of an inactive ingredient.");

        var selectedUnit = ingredient.Units.FirstOrDefault(unit =>
            unit.IsPackaging &&
            unit.Packages.Any(package =>
                package.Id == dto.StockPackageId));

        if (selectedUnit is null)
            return Result<SetCurrentStockPackageResultDto>.Failure(
                "The selected package does not belong to this ingredient's packaging units.");

        var selectedPackage = selectedUnit.Packages.First(
            package => package.Id == dto.StockPackageId);

        if (selectedPackage.Status == PackageStatus.Returned)
            return Result<SetCurrentStockPackageResultDto>.Failure(
                "A returned package cannot be selected as the current stock source.");

        ingredient.CurrentStockPackageId = selectedPackage.Id;

        var otherOpenedPackages = ingredient.Units
            .Where(unit => unit.IsPackaging)
            .SelectMany(unit => unit.Packages
                .Where(package =>
                    package.Id != selectedPackage.Id &&
                    package.Status == PackageStatus.Opened)
                .Select(package => new StockPackageDto
                {
                    Id = package.Id,
                    IngredientUnitId = unit.Id,
                    UnitName = unit.Unit.Name,
                    UnitSymbol = unit.Unit.Symbol,
                    BaseUnitSymbol = ingredient.BaseUnit.Symbol,
                    RemainingQuantity = package.RemainingQuantity,
                    RemainingValue = package.RemainingValue,
                    Status = package.Status,
                    CreatedAtUtc = package.CreatedAtUtc
                }))
            .OrderByDescending(package => package.CreatedAtUtc)
            .ToList();

        await _unitOfWork.SaveChangesAsync();

        var result = new SetCurrentStockPackageResultDto
        {
            CurrentStockPackageId = selectedPackage.Id,
            OtherOpenedPackages = otherOpenedPackages
        };

        var message = otherOpenedPackages.Count == 0
            ? "Current stock source updated successfully."
            : $"Current stock source updated. There are {otherOpenedPackages.Count} other opened package(s) for this ingredient.";

        return Result<SetCurrentStockPackageResultDto>.Success(
            result,
            message);
    }

    public async Task<Result> UpdateAsync(UpdateIngredientDto dto)
    {
        if (dto.Id <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (string.IsNullOrWhiteSpace(dto.Name))
            return Result.Failure("Ingredient name is required.");

        var name = dto.Name.Trim();

        if (name.Length > 150)
            return Result.Failure(
                "Ingredient name cannot exceed 150 characters.");

        var ingredient = await _unitOfWork.Ingredients
            .GetForUpdateAsync(dto.Id);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        var nameExists = await _unitOfWork.Ingredients
            .ExistsByNameAsync(name, ingredient.Id);

        if (nameExists)
            return Result.Failure("Ingredient name already exists.");

        ingredient.Name = name;

        await _unitOfWork.SaveChangesAsync();

        return Result.Success("Ingredient updated successfully.");
    }

    public async Task<Result> SetActiveAsync(int id, bool isActive)
    {
        if (id <= 0)
            return Result.Failure("Invalid ingredient ID.");

        var ingredient = await _unitOfWork.Ingredients
            .GetForUpdateAsync(id);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (ingredient.IsActive == isActive)
        {
            var message = isActive
                ? "Ingredient is already active."
                : "Ingredient is already inactive.";

            return Result.Success(message);
        }

        ingredient.IsActive = isActive;

        await _unitOfWork.SaveChangesAsync();

        var successMessage = isActive
            ? "Ingredient activated successfully."
            : "Ingredient deactivated successfully.";

        return Result.Success(successMessage);
    }

    public async Task<Result> AddUnitAsync(AddIngredientUnitDto dto)
    {
        if (dto.IngredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (dto.UnitId <= 0)
            return Result.Failure("Invalid unit ID.");

        if (dto.ConversionFactor <= 0)
            return Result.Failure("Conversion factor must be greater than zero.");

        if (decimal.Round(dto.ConversionFactor, 6) != dto.ConversionFactor)
            return Result.Failure(
                "Conversion factor cannot have more than 6 decimal places.");

        if (dto.ConversionFactor >
            (decimal)long.MaxValue / InventoryPrecision.QuantityScale)
            return Result.Failure("Conversion factor is too large.");

        var ingredient = await _unitOfWork.Ingredients
            .GetForUnitManagementAsync(dto.IngredientId);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result.Failure("Cannot add units to an inactive ingredient.");

        var unit = await _unitOfWork.Units.GetByIdAsync(dto.UnitId);

        if (unit is null)
            return Result.Failure("Unit was not found.");

        if (unit.IsSystem && unit.Dimension != ingredient.BaseUnit.Dimension)
            return Result.Failure(
                "Unit dimension must match the ingredient base unit dimension.");

        if (ingredient.Units.Any(x => x.UnitId == unit.Id))
            return Result.Failure("This unit is already assigned to the ingredient.");

        var conversionFactor =
            dto.ConversionFactor * InventoryPrecision.QuantityScale;

        ingredient.Units.Add(new IngredientUnit
        {
            IngredientId = ingredient.Id,
            UnitId = unit.Id,
            ConversionFactor = decimal.ToInt64(conversionFactor),
            IsPackaging = dto.IsPackaging,
            StockBalance = new IngredientStockBalance
            {
                Quantity = 0,
                UnassignedQuantity = 0,
                InventoryValue = 0,
                UpdatedAtUtc = DateTime.UtcNow
            }
        });

        await _unitOfWork.SaveChangesAsync();

        return Result.Success("Ingredient unit added successfully.");
    }
}
