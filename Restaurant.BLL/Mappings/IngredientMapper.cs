using Restaurant.BLL.DTOs;
using Restaurant.DAL.Entities;

namespace Restaurant.BLL.Mappings;

public static class IngredientMapper
{
    public static IngredientListDto ToListDto(Ingredient ingredient)
    {
        return new IngredientListDto
        {
            Id = ingredient.Id,
            Name = ingredient.Name,
            BaseUnitName = ingredient.BaseUnit.Name,
            BaseUnitSymbol = ingredient.BaseUnit.Symbol,
            IsActive = ingredient.IsActive,
            StockQuantity = ingredient.StockBalance!.Quantity,
            InventoryValue = ingredient.StockBalance.InventoryValue
        };
    }

    public static IngredientDetailsDto ToDetailsDto(Ingredient ingredient)
    {
        return new IngredientDetailsDto
        {
            Id = ingredient.Id,
            Name = ingredient.Name,
            BaseUnitId = ingredient.BaseUnitId,
            BaseUnitName = ingredient.BaseUnit.Name,
            BaseUnitSymbol = ingredient.BaseUnit.Symbol,
            IsActive = ingredient.IsActive,
            CreatedAtUtc = ingredient.CreatedAtUtc,
            StockQuantity = ingredient.StockBalance!.Quantity,
            InventoryValue = ingredient.StockBalance.InventoryValue,
            CurrentStockPackageId = ingredient.CurrentStockPackageId,
            StockUpdatedAtUtc = ingredient.StockBalance.UpdatedAtUtc,

            Units = ingredient.Units
                .Select(x => new IngredientUnitDto
                {
                    IngredientUnitId = x.Id,
                    UnitId = x.UnitId,
                    UnitName = x.Unit.Name,
                    UnitSymbol = x.Unit.Symbol,
                    ConversionFactor = x.ConversionFactor
                        / (decimal)InventoryPrecision.QuantityScale,
                        IsPackaging = x.IsPackaging,
                    StockQuantity = x.StockBalance!.Quantity,
                    Packages = x.Packages
                        .OrderByDescending(p => p.CreatedAtUtc)
                        .Select(p => new StockPackageDto
                        {
                            Id = p.Id,
                            IngredientUnitId = x.Id,
                            UnitName = x.Unit.Name,
                            UnitSymbol = x.Unit.Symbol,
                            BaseUnitSymbol = ingredient.BaseUnit.Symbol,
                            RemainingQuantity = p.RemainingQuantity,
                            RemainingValue = p.RemainingValue,
                            Status = p.Status,
                            CreatedAtUtc = p.CreatedAtUtc
                        })
                        .ToList()
                })
                .ToList()
        };
    }
}
