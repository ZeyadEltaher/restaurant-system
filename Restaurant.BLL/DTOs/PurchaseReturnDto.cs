namespace Restaurant.BLL.DTOs;

public class PurchaseReturnDto
{
    public int IngredientId { get; set; }
    public long StockPackageId { get; set; }
    public string? Notes { get; set; }
}
