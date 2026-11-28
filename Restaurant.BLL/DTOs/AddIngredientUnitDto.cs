namespace Restaurant.BLL.DTOs;

public class AddIngredientUnitDto
{
    public int IngredientId { get; set; }
    public int UnitId { get; set; }
    public decimal ConversionFactor { get; set; }
    public bool IsPackaging { get; set; }
}
