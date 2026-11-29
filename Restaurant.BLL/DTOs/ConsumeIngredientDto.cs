namespace Restaurant.BLL.DTOs;

public class ConsumeIngredientDto
{
    public int IngredientId { get; set; }

    public int IngredientUnitId { get; set; }
    public long? OrderLineId { get; set; }

    // Consumption quantity in the ingredient's base unit.
    public decimal BaseQuantity { get; set; }

    public string? Notes { get; set; }
}
