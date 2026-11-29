namespace Restaurant.BLL.DTOs;

public sealed class RecipeIngredientInputDto
{
    public int IngredientId { get; set; }
    public int IngredientUnitId { get; set; }
    // Input quantity scaled by InventoryPrecision.QuantityScale.
    public long QuantityScaled { get; set; }
    public bool IsOptional { get; set; }
    public string? PreparationNote { get; set; }
}