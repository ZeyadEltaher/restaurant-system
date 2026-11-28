namespace Restaurant.BLL.DTOs;

public class AdjustmentStockLineDto
{
    public int IngredientUnitId { get; set; }

    // Adjustment quantity in the selected ingredient-specific unit.
    public decimal Quantity { get; set; }
}
