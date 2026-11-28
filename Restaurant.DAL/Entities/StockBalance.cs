namespace Restaurant.DAL.Entities;

public class StockBalance
{
    public int IngredientId { get; set; }

    // Quantity in the ingredient's base unit, using QuantityScale.
    // Negative values are allowed.
    public long Quantity { get; set; }

    // Total inventory value in the smallest currency unit (piastres).
    // Negative values are allowed.
    public long InventoryValue { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public Ingredient Ingredient { get; set; } = null!;
}
