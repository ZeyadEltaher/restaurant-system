namespace Restaurant.DAL.Entities;

public class Recipe
{
    public int Id { get; set; }
    public int MenuItemId { get; set; }
    // Batch yield expressed as an integer number of servings.
    public int YieldServings { get; set; } = 1;
    public string? Instructions { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public MenuItem MenuItem { get; set; } = null!;
    public ICollection<RecipeIngredient> Ingredients { get; set; } = new List<RecipeIngredient>();
}