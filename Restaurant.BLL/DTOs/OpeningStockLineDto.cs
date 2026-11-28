namespace Restaurant.BLL.DTOs;

public class OpeningStockLineDto
{
    public int IngredientUnitId { get; set; }

    // Original package quantity in Base Unit.
    public decimal OriginalQuantity { get; set; }

    // Actual remaining quantity in Base Unit.
    public decimal RemainingQuantity { get; set; }

    // Original value of this package in EGP.
    public decimal TotalValue { get; set; }
}
