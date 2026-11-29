using Restaurant.DAL.Entities;

namespace Restaurant.BLL.DTOs;

public sealed class StockPackageDto
{
    public long Id { get; set; }

    public decimal RemainingQuantityDisplay =>
        RemainingQuantity / (decimal)InventoryPrecision.QuantityScale;

    public decimal RemainingValueDisplay => RemainingValue / 100m;

    public int IngredientUnitId { get; set; }

    public string UnitName { get; set; } = string.Empty;

    public string UnitSymbol { get; set; } = string.Empty;

    public string BaseUnitSymbol { get; set; } = string.Empty;

    public string RemainingQuantityWithUnitDisplay =>
        $"{RemainingQuantityDisplay:0.######} {BaseUnitSymbol}";

    public long RemainingQuantity { get; set; }

    public long RemainingValue { get; set; }

    public PackageStatus Status { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
