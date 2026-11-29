using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Implementations;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;

namespace Restaurant.Tests;

public class MenuServiceTests
{
    [Fact]
    public async Task SaveMenuItemAndRecipe_ShouldPersistUnitSnapshotAndOptionalLine()
    {
        await using var connection=new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options=new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db=new ApplicationDbContext(options); await db.Database.EnsureCreatedAsync();
        var unit=await db.Units.SingleAsync(x=>x.Id==2);
        var ingredient=new Ingredient{Name="Flour",BaseUnit=unit,CreatedAtUtc=DateTime.UtcNow};
        db.Ingredients.Add(ingredient); await db.SaveChangesAsync();
        var ingredientUnit=new IngredientUnit{Ingredient=ingredient,Unit=unit,IsPackaging=false,ConversionFactor=InventoryPrecision.QuantityScale};
        db.IngredientUnits.Add(ingredientUnit);await db.SaveChangesAsync();
        var service=new MenuService(db);
        var menuResult=await service.SaveMenuItemAsync(new SaveMenuItemDto{Name="Bread",PriceMinorUnits=2500});
        Assert.True(menuResult.IsSuccess);
        var recipeResult=await service.SaveRecipeAsync(new SaveRecipeDto{MenuItemId=menuResult.Data!.Id,YieldServings=2,Ingredients=[new RecipeIngredientInputDto{IngredientId=ingredient.Id,IngredientUnitId=ingredientUnit.Id,QuantityScaled=500_000,IsOptional=true,PreparationNote="Sift"}]});
        Assert.True(recipeResult.IsSuccess);
        var recipe=await db.RecipeIngredients.SingleAsync();
        Assert.Equal(500_000,recipe.QuantityBaseUnits);
        Assert.Equal(500_000,recipe.UnitQuantityScaled);
        Assert.Equal(InventoryPrecision.QuantityScale,recipe.ConversionFactorSnapshot);
        Assert.True(recipe.IsOptional);
        var details=await service.GetRecipeAsync(menuResult.Data.Id);
        Assert.True(details.IsSuccess);Assert.Equal(2,details.Data!.YieldServings);Assert.Equal(500_000,details.Data.Ingredients.Single().QuantityScaled);
    }

    [Fact]
    public async Task SaveRecipe_ShouldRejectDuplicateIngredientsAndInvalidYield()
    {
        await using var connection=new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        var options=new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db=new ApplicationDbContext(options); await db.Database.EnsureCreatedAsync();
        var unit=await db.Units.SingleAsync(x=>x.Id==2);
        var ingredient=new Ingredient{Name="Sugar",BaseUnit=unit,CreatedAtUtc=DateTime.UtcNow};
        db.Ingredients.Add(ingredient);await db.SaveChangesAsync();
        var iu=new IngredientUnit{Ingredient=ingredient,Unit=unit,IsPackaging=false,ConversionFactor=InventoryPrecision.QuantityScale};
        db.IngredientUnits.Add(iu);await db.SaveChangesAsync();
        var svc=new MenuService(db);
        var item=await svc.SaveMenuItemAsync(new SaveMenuItemDto{Name="Cake",PriceMinorUnits=1000});Assert.True(item.IsSuccess);
        var badYield=await svc.SaveRecipeAsync(new SaveRecipeDto{MenuItemId=item.Data!.Id,YieldServings=0,Ingredients=[new RecipeIngredientInputDto{IngredientId=ingredient.Id,IngredientUnitId=iu.Id,QuantityScaled=1000}]});Assert.False(badYield.IsSuccess);
        var duplicate=await svc.SaveRecipeAsync(new SaveRecipeDto{MenuItemId=item.Data.Id,YieldServings=1,Ingredients=[new RecipeIngredientInputDto{IngredientId=ingredient.Id,IngredientUnitId=iu.Id,QuantityScaled=1000},new RecipeIngredientInputDto{IngredientId=ingredient.Id,IngredientUnitId=iu.Id,QuantityScaled=1000}]});Assert.False(duplicate.IsSuccess);
    }
}
