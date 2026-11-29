using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;

namespace Restaurant.BLL.Services.Interfaces;

public interface IMenuService
{
    Task<Result<IReadOnlyList<MenuItemDto>>> GetMenuAsync();
    Task<Result<MenuItemDto>> SaveMenuItemAsync(SaveMenuItemDto dto);
    Task<Result> SaveRecipeAsync(SaveRecipeDto dto);
    Task<Result<RecipeDetailsDto>> GetRecipeAsync(int menuItemId);
}