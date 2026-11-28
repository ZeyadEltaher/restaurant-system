namespace Restaurant.BLL.DTOs;

public class OpenStockDto
{
    public int IngredientId { get; set; }
    public List<OpeningStockLineDto> Lines { get; set; } = new();
    public string? Notes { get; set; }
}
