namespace Restaurant.BLL.DTOs;

public sealed class MenuItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    public long PriceMinorUnits { get; set; }
    public decimal PriceEgp => PriceMinorUnits / 100m;
    public bool IsActive { get; set; }
    public int? RecipeId { get; set; }
    public int RecipeYieldServings { get; set; }
    public decimal RecipeCostMinorUnits { get; set; }
    public decimal CostPerServingMinorUnits { get; set; }
    public string PriceDisplay => $"{PriceEgp:0.00} EGP";
    public string RecipeCostDisplay => RecipeId.HasValue ? $"{RecipeCostMinorUnits / 100m:0.00} EGP" : "No recipe";
    public string CostPerServingDisplay => RecipeId.HasValue && RecipeYieldServings > 0 ? $"{CostPerServingMinorUnits / 100m:0.00} EGP / serving" : "No recipe";
}