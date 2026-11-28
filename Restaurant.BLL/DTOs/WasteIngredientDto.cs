namespace Restaurant.BLL.DTOs;

public class WasteIngredientDto
{
    public int IngredientId { get; set; }

    public int IngredientUnitId { get; set; }

    // Waste quantity in the ingredient's base unit.
    public decimal BaseQuantity { get; set; }

    public string? Notes { get; set; }
}
