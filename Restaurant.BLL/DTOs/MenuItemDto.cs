namespace Restaurant.BLL.DTOs;

public sealed class MenuItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long PriceMinorUnits { get; set; }
    public bool IsActive { get; set; }
    public int? RecipeId { get; set; }
    public int RecipeYieldServings { get; set; }
    public decimal RecipeCostMinorUnits { get; set; }
    public decimal CostPerServingMinorUnits { get; set; }
}