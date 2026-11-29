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

    public long InventoryValue { get; set; }

    public long? CurrentStockPackageId { get; set; }

    public DateTime StockUpdatedAtUtc { get; set; }

    public List<IngredientUnitDto> Units { get; set; } = [];
}
