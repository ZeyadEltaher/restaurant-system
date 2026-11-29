namespace Restaurant.BLL.DTOs;

public class PurchaseStockLineDto
{
    public int IngredientUnitId { get; set; }

    // Number of physical packages purchased.
    public int PackageCount { get; set; }

    // Total purchase cost for all packages in this line, in EGP.
    public decimal TotalValue { get; set; }
}
