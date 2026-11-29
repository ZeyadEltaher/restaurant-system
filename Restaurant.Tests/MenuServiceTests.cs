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

    [Fact]
    public async Task SaveRecipe_ShouldRejectUnitBelongingToAnotherIngredient()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var unit = await db.Units.SingleAsync(x => x.Id == 2);
        var flour = new Ingredient { Name = "Flour", BaseUnit = unit, CreatedAtUtc = DateTime.UtcNow };
        var sugar = new Ingredient { Name = "Sugar", BaseUnit = unit, CreatedAtUtc = DateTime.UtcNow };
        db.Ingredients.AddRange(flour, sugar);
        await db.SaveChangesAsync();
        var flourUnit = new IngredientUnit { Ingredient = flour, Unit = unit, ConversionFactor = InventoryPrecision.QuantityScale };
        var sugarUnit = new IngredientUnit { Ingredient = sugar, Unit = unit, ConversionFactor = InventoryPrecision.QuantityScale };
        db.IngredientUnits.AddRange(flourUnit, sugarUnit);
        await db.SaveChangesAsync();
        var service = new MenuService(db);
        var menu = await service.SaveMenuItemAsync(new SaveMenuItemDto { Name = "Bread", PriceMinorUnits = 1200 });
        var result = await service.SaveRecipeAsync(new SaveRecipeDto {
            MenuItemId = menu.Data!.Id, YieldServings = 1,
            Ingredients = [new RecipeIngredientInputDto {
                IngredientId = flour.Id, IngredientUnitId = sugarUnit.Id, QuantityScaled = 100_000
            }]
        });
        Assert.False(result.IsSuccess);
        Assert.Contains("active ingredient", result.Message!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SaveMenuItem_ShouldRejectCaseInsensitiveDuplicateName()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var service = new MenuService(db);
        Assert.True((await service.SaveMenuItemAsync(new SaveMenuItemDto { Name = "Latte", PriceMinorUnits = 1000 })).IsSuccess);
        var duplicate = await service.SaveMenuItemAsync(new SaveMenuItemDto { Name = " latte ", PriceMinorUnits = 1000 });
        Assert.False(duplicate.IsSuccess);
    }

    [Fact]
    public async Task SaveRecipe_ShouldReplaceExistingLinesWhenEdited()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var unit = await db.Units.SingleAsync(x => x.Id == 2);
        var ingredient = new Ingredient { Name = "Coffee", BaseUnit = unit, CreatedAtUtc = DateTime.UtcNow };
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
        var ingredientUnit = new IngredientUnit { Ingredient = ingredient, Unit = unit, ConversionFactor = InventoryPrecision.QuantityScale };
        db.IngredientUnits.Add(ingredientUnit);
        await db.SaveChangesAsync();
        var service = new MenuService(db);
        var menu = await service.SaveMenuItemAsync(new SaveMenuItemDto { Name = "Espresso", PriceMinorUnits = 800 });
        var first = new SaveRecipeDto { MenuItemId = menu.Data!.Id, YieldServings = 1,
            Ingredients = [new RecipeIngredientInputDto { IngredientId = ingredient.Id, IngredientUnitId = ingredientUnit.Id, QuantityScaled = 100_000 }] };
        Assert.True((await service.SaveRecipeAsync(first)).IsSuccess);
        first.YieldServings = 2;
        first.Ingredients[0].QuantityScaled = 250_000;
        Assert.True((await service.SaveRecipeAsync(first)).IsSuccess);
        Assert.Single(await db.RecipeIngredients.ToListAsync());
        var details = await service.GetRecipeAsync(menu.Data.Id);
        Assert.Equal(2, details.Data!.YieldServings);
        Assert.Equal(250_000, details.Data.Ingredients.Single().QuantityScaled);
        Assert.Equal(unit.Name, details.Data.Ingredients.Single().UnitName);
    }

    [Fact]
    public async Task GetMenu_ShouldCalculateCurrentStockRecipeCostAndCostPerServing()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var unit = await db.Units.SingleAsync(x => x.Id == 2);
        var ingredient = new Ingredient
        {
            Name = "Coffee Beans",
            BaseUnit = unit,
            CreatedAtUtc = DateTime.UtcNow,
            StockBalance = new StockBalance
            {
                Quantity = 1_000_000,
                InventoryValue = 2_000,
                UpdatedAtUtc = DateTime.UtcNow
            }
        };
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
        var ingredientUnit = new IngredientUnit
        {
            Ingredient = ingredient, Unit = unit,
            ConversionFactor = InventoryPrecision.QuantityScale
        };
        db.IngredientUnits.Add(ingredientUnit);
        await db.SaveChangesAsync();
        var service = new MenuService(db);
        var menu = await service.SaveMenuItemAsync(new SaveMenuItemDto { Name = "Double Espresso", PriceMinorUnits = 900 });
        Assert.True(menu.IsSuccess);
        Assert.True((await service.SaveRecipeAsync(new SaveRecipeDto
        {
            MenuItemId = menu.Data!.Id,
            YieldServings = 2,
            Ingredients = [new RecipeIngredientInputDto {
                IngredientId = ingredient.Id,
                IngredientUnitId = ingredientUnit.Id,
                QuantityScaled = 500_000
            }]
        })).IsSuccess);

        var listed = (await service.GetMenuAsync()).Data!.Single();
        Assert.Equal(1_000m, listed.RecipeCostMinorUnits);
        Assert.Equal(500m, listed.CostPerServingMinorUnits);
    }

    [Fact]
    public async Task SaveRecipe_ShouldRejectPackagingUnitsAsRecipeMeasurements()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var unit = await db.Units.SingleAsync(x => x.Id == 2);
        var ingredient = new Ingredient { Name = "Rice", BaseUnit = unit, CreatedAtUtc = DateTime.UtcNow };
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
        var packageUnit = new IngredientUnit {
            Ingredient = ingredient, Unit = unit, IsPackaging = true,
            ConversionFactor = InventoryPrecision.QuantityScale
        };
        db.IngredientUnits.Add(packageUnit);
        await db.SaveChangesAsync();
        var service = new MenuService(db);
        var menu = await service.SaveMenuItemAsync(new SaveMenuItemDto { Name = "Rice Bowl", PriceMinorUnits = 1500 });
        var result = await service.SaveRecipeAsync(new SaveRecipeDto {
            MenuItemId = menu.Data!.Id, YieldServings = 1,
            Ingredients = [new RecipeIngredientInputDto {
                IngredientId = ingredient.Id, IngredientUnitId = packageUnit.Id, QuantityScaled = 1_000_000
            }]
        });
        Assert.False(result.IsSuccess);
    }
}
