using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;

namespace Restaurant.BLL.Services.Implementations;

public sealed class MenuService : IMenuService
{
    private readonly ApplicationDbContext _db;
    public MenuService(ApplicationDbContext db) => _db = db;

    public async Task<Result<IReadOnlyList<MenuItemDto>>> GetMenuAsync()
    {
        var items = await _db.MenuItems.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var recipes = await _db.Recipes.AsNoTracking()
            .Include(x => x.Ingredients).ThenInclude(x => x.Ingredient).ThenInclude(x => x.StockBalance)
            .ToListAsync();
        var recipesByMenuItem = recipes.ToDictionary(x => x.MenuItemId);
        var result = items.Select(x => {
            recipesByMenuItem.TryGetValue(x.Id, out var recipe);
            var cost = CalculateRecipeCost(recipe);
            return new MenuItemDto {
                Id=x.Id, Name=x.Name, Description=x.Description, ImagePath=x.ImagePath, PriceMinorUnits=x.PriceMinorUnits,
                IsActive=x.IsActive, RecipeId=recipe?.Id, RecipeYieldServings=recipe?.YieldServings ?? 0,
                RecipeCostMinorUnits=cost, CostPerServingMinorUnits=recipe is null || recipe.YieldServings<=0 ? 0 : cost/recipe.YieldServings
            };
        }).ToList();
        return Result<IReadOnlyList<MenuItemDto>>.Success(result);
    }

    private static decimal CalculateRecipeCost(Recipe? recipe)
    {
        if(recipe is null) return 0;
        decimal total=0;
        foreach(var line in recipe.Ingredients)
        {
            var balance=line.Ingredient.StockBalance;
            if(balance is null || balance.Quantity<=0 || balance.InventoryValue<=0) continue;
            var estimatedLineCost=(decimal)line.QuantityBaseUnits*balance.InventoryValue/balance.Quantity;
            total+=decimal.Round(estimatedLineCost,0,MidpointRounding.AwayFromZero);
        }
        return total;
    }

    public async Task<Result<MenuItemDto>> SaveMenuItemAsync(SaveMenuItemDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name)) return Result<MenuItemDto>.Failure("Menu item name is required.");
        var name=dto.Name.Trim();
        if (name.Length==0 || name.Length>150) return Result<MenuItemDto>.Failure("Menu item name is required (max 150 characters).");
        if (dto.PriceMinorUnits<0) return Result<MenuItemDto>.Failure("Menu price cannot be negative.");
        if (dto.Description?.Length>1000) return Result<MenuItemDto>.Failure("Description cannot exceed 1000 characters.");
        if (dto.ImagePath?.Length>500) return Result<MenuItemDto>.Failure("Image path cannot exceed 500 characters.");
        if (await _db.MenuItems.AnyAsync(x=>x.Name.ToLower()==name.ToLower() && x.Id!=dto.Id))
            return Result<MenuItemDto>.Failure("A menu item with this name already exists.");
        MenuItem item;
        if(dto.Id is null) { item=new MenuItem { CreatedAtUtc=DateTime.UtcNow }; _db.MenuItems.Add(item); }
        else { item=await _db.MenuItems.FindAsync(dto.Id.Value); if (item is null) return Result<MenuItemDto>.Failure("Menu item not found."); }
        item.Name=name; item.Description=dto.Description?.Trim(); item.ImagePath=dto.ImagePath; item.PriceMinorUnits=dto.PriceMinorUnits; item.IsActive=dto.IsActive;
        await _db.SaveChangesAsync();
        return Result<MenuItemDto>.Success(new MenuItemDto { Id=item.Id,Name=item.Name,Description=item.Description,ImagePath=item.ImagePath,PriceMinorUnits=item.PriceMinorUnits,IsActive=item.IsActive });
    }

    public async Task<Result> SaveRecipeAsync(SaveRecipeDto dto)
    {
        if(dto.MenuItemId<=0) return Result.Failure("A valid menu item is required.");
        if(dto.Ingredients is null) return Result.Failure("Recipe ingredients are required.");
        if(dto.YieldServings<=0) return Result.Failure("Recipe yield must be at least one serving.");
        if(dto.Instructions?.Length>4000) return Result.Failure("Recipe instructions cannot exceed 4000 characters.");
        if(dto.Ingredients.Count==0) return Result.Failure("A recipe must contain at least one ingredient.");
        if(dto.Ingredients.Any(x=>x.QuantityScaled<=0)) return Result.Failure("Recipe quantities must be positive.");
        if(dto.Ingredients.Select(x=>x.IngredientId).Distinct().Count()!=dto.Ingredients.Count)
            return Result.Failure("Each ingredient can appear only once in a recipe. Combine its quantities.");
        var item=await _db.MenuItems.FirstOrDefaultAsync(x=>x.Id==dto.MenuItemId);
        if(item is null) return Result.Failure("Menu item not found.");
        if(!item.IsActive) return Result.Failure("Activate the menu item before editing its recipe.");
        var recipe=await _db.Recipes.Include(x=>x.Ingredients).FirstOrDefaultAsync(x=>x.MenuItemId==dto.MenuItemId);
        var ids=dto.Ingredients.Select(x=>x.IngredientId).ToArray();
        var units=dto.Ingredients.Select(x=>x.IngredientUnitId).ToArray();
        var valid=await _db.IngredientUnits.AsNoTracking().Include(x=>x.Ingredient)
            .Where(x=>ids.Contains(x.IngredientId)&&units.Contains(x.Id)&&x.Ingredient.IsActive&&!x.IsPackaging)
            .Select(x=>new {x.Id,x.IngredientId,x.ConversionFactor,x.UnitId,x.Ingredient.Name})
            .ToListAsync();
        if(valid.Count!=dto.Ingredients.Count || dto.Ingredients.Any(input=>!valid.Any(u=>u.Id==input.IngredientUnitId&&u.IngredientId==input.IngredientId)))
            return Result.Failure("Every recipe line must use an active ingredient and one of its configured units.");
        foreach(var input in dto.Ingredients)
            if(input.PreparationNote?.Length>500) return Result.Failure("Preparation notes cannot exceed 500 characters.");
        List<RecipeIngredient> lines;
        try
        {
            lines=dto.Ingredients.Select(input=>{
                var unit=valid.Single(x=>x.Id==input.IngredientUnitId);
                var baseQuantity=UnitConversion.ToBaseUnits(input.QuantityScaled,unit.ConversionFactor);
                if(baseQuantity<=0) throw new InvalidOperationException("The converted quantity is below supported precision.");
                return new RecipeIngredient { IngredientId=input.IngredientId,IngredientUnitId=input.IngredientUnitId,UnitQuantityScaled=input.QuantityScaled,ConversionFactorSnapshot=unit.ConversionFactor,QuantityBaseUnits=baseQuantity,IsOptional=input.IsOptional,PreparationNote=input.PreparationNote?.Trim() };
            }).ToList();
        }
        catch (Exception ex) when (ex is OverflowException or ArgumentOutOfRangeException or InvalidOperationException)
        {
            return Result.Failure($"Recipe quantity conversion failed: {ex.Message}");
        }
        if(recipe is null) _db.Recipes.Add(new Recipe { MenuItemId=item.Id,YieldServings=dto.YieldServings,Instructions=dto.Instructions?.Trim(),UpdatedAtUtc=DateTime.UtcNow,Ingredients=lines });
        else { recipe.YieldServings=dto.YieldServings; recipe.Instructions=dto.Instructions?.Trim(); recipe.UpdatedAtUtc=DateTime.UtcNow; _db.RecipeIngredients.RemoveRange(recipe.Ingredients); recipe.Ingredients=lines; }
        await _db.SaveChangesAsync();
        return Result.Success("Recipe saved.");
    }

    public async Task<Result<RecipeDetailsDto>> GetRecipeAsync(int menuItemId)
    {
        var recipe=await _db.Recipes.AsNoTracking().Include(x=>x.MenuItem).Include(x=>x.Ingredients).ThenInclude(x=>x.Ingredient)
            .Include(x=>x.Ingredients).ThenInclude(x=>x.IngredientUnit).ThenInclude(x=>x.Unit)
            .FirstOrDefaultAsync(x=>x.MenuItemId==menuItemId);
        if(recipe is null) return Result<RecipeDetailsDto>.Failure("Recipe not found.");
        var lines=recipe.Ingredients.Select(x=>new RecipeIngredientDetailDto {IngredientId=x.IngredientId,IngredientName=x.Ingredient.Name,UnitName=x.IngredientUnit.Unit.Name,UnitSymbol=x.IngredientUnit.Unit.Symbol,QuantityBaseUnits=x.QuantityBaseUnits,ConversionFactorSnapshot=x.ConversionFactorSnapshot,QuantityScaled=x.UnitQuantityScaled,IngredientUnitId=x.IngredientUnitId,IsOptional=x.IsOptional,PreparationNote=x.PreparationNote}).ToList();
        return Result<RecipeDetailsDto>.Success(new RecipeDetailsDto {MenuItemId=menuItemId,YieldServings=recipe.YieldServings,Instructions=recipe.Instructions,Ingredients=lines});
    }
}