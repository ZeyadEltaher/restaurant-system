namespace Restaurant.BLL.DTOs;

public class IngredientListDto
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string BaseUnitName { get; set; } = string.Empty;

    public string BaseUnitSymbol { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public long StockQuantity { get; set; }

    public long InventoryValue { get; set; }
}
