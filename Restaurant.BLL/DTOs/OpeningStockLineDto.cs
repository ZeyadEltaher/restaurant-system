namespace Restaurant.BLL.DTOs;

public class OpeningStockLineDto
{
    public int IngredientUnitId { get; set; }

    // Original package quantity expressed in the selected packaging unit.
    public decimal OriginalQuantity { get; set; }

    // Actual remaining quantity expressed in the selected packaging unit.
    public decimal RemainingQuantity { get; set; }

    // Original value of this package in EGP.
    public decimal TotalValue { get; set; }
}
