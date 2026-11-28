namespace Restaurant.BLL.DTOs;

public class PurchaseStockDto
{
    public int IngredientId { get; set; }
    public List<PurchaseStockLineDto> Lines { get; set; } = new();
    public string? Notes { get; set; }
}
