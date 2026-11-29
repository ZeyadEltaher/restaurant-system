namespace Restaurant.DAL.Entities;

public class RecipeIngredient
{
    public int Id { get; set; }
    public int RecipeId { get; set; }
    public int IngredientId { get; set; }
    // Quantity in ingredient base units, using InventoryPrecision.QuantityScale.
    public long QuantityBaseUnits { get; set; }
    public int IngredientUnitId { get; set; }
    public long UnitQuantityScaled { get; set; }
    public long ConversionFactorSnapshot { get; set; }
    public bool IsOptional { get; set; }
    public string? PreparationNote { get; set; }
    public Recipe Recipe { get; set; } = null!;
    public Ingredient Ingredient { get; set; } = null!;
    public IngredientUnit IngredientUnit { get; set; } = null!;
}