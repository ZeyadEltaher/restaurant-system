namespace Restaurant.BLL.DTOs;

public class AdjustStockDto
{
    public int IngredientId { get; set; }
    public List<AdjustmentStockLineDto> Lines { get; set; } = new();
    public string? Notes { get; set; }
}
