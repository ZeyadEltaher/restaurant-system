namespace Restaurant.BLL.DTOs;

public class IngredientDetailsDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int BaseUnitId { get; set; }

    public string BaseUnitName { get; set; } = string.Empty;

    public string BaseUnitSymbol { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public bool HasOpeningStock { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public long StockQuantity { get; set; }

    public decimal StockQuantityDisplay =>
        StockQuantity / (decimal)Restaurant.DAL.Entities.InventoryPrecision.QuantityScale;

    public string StockQuantityWithUnitDisplay =>
        $"{StockQuantityDisplay:0.######} {BaseUnitSymbol}";

    public long InventoryValue { get; set; }

    public decimal InventoryValueDisplay => InventoryValue / 100m;

    public long? CurrentStockPackageId { get; set; }

    public DateTime StockUpdatedAtUtc { get; set; }

    public List<IngredientUnitDto> Units { get; set; } = [];
}
