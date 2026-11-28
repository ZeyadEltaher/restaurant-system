namespace Restaurant.DAL.Entities;

public class IngredientStockBalance
{
    public int IngredientUnitId { get; set; }

    // Total quantity for this ingredient-specific unit.
    public long Quantity { get; set; }

    // Quantity not assigned to any physical package.
    // May become negative when consumption exceeds tracked package stock.
    public long UnassignedQuantity { get; set; }

    // Inventory value in piastres, isolated per ingredient unit.
    public long InventoryValue { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public IngredientUnit IngredientUnit { get; set; } = null!;
}
