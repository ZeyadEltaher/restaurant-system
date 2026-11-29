namespace Restaurant.BLL.DTOs;

public sealed class SaveRecipeDto
{
    public int MenuItemId { get; set; }
    public int YieldServings { get; set; } = 1;
    public string? Instructions { get; set; }
    public List<RecipeIngredientInputDto> Ingredients { get; set; } = [];
}