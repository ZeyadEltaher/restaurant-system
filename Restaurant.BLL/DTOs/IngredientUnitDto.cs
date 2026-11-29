namespace Restaurant.BLL.DTOs;

public class IngredientUnitDto
{
    public int IngredientUnitId { get; set; }
    public int UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string UnitSymbol { get; set; } = string.Empty;
    public decimal ConversionFactor { get; set; }
    public bool IsPackaging { get; set; }
    public long StockQuantity { get; set; }

    public decimal StockQuantityDisplay =>
        StockQuantity / (decimal)Restaurant.DAL.Entities.InventoryPrecision.QuantityScale;

    public List<StockPackageDto> Packages { get; set; } = [];
}
