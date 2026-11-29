namespace Restaurant.BLL.DTOs;

public sealed class RecipeDetailsDto
{
    public int MenuItemId { get; set; }
    public int YieldServings { get; set; }
    public string? Instructions { get; set; }
    public List<RecipeIngredientDetailDto> Ingredients { get; set; } = [];
}
public sealed class RecipeIngredientDetailDto
{
    public int IngredientId { get; set; }
    public string IngredientName { get; set; } = string.Empty;
    public int IngredientUnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public long QuantityScaled { get; set; }
    public long QuantityBaseUnits { get; set; }
    public long ConversionFactorSnapshot { get; set; }
    public long QuantityScaled { get; set; }
    public int IngredientUnitId { get; set; }
    public bool IsOptional { get; set; }
    public string? PreparationNote { get; set; }
}