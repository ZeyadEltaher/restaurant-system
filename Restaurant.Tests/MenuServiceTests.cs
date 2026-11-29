using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Implementations;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Implementations;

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
        Assert.Contains("active ingredient", result.Message!.ToLowerInvariant());
    }


    [Fact]
    public async Task MenuItem_ShouldPersistAndReturnOptionalImagePath()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var service = new MenuService(db);

        var saved = await service.SaveMenuItemAsync(new SaveMenuItemDto
        {
            Name = "Pasta",
            PriceMinorUnits = 17500,
            ImagePath = "/local/menu-images/pasta.webp"
        });

        Assert.True(saved.IsSuccess);
        Assert.Equal("/local/menu-images/pasta.webp", saved.Data!.ImagePath);
        var loaded = await service.GetMenuAsync();
        Assert.Equal("/local/menu-images/pasta.webp", loaded.Data!.Single().ImagePath);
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
    public async Task PurchasePackagingUnit_ShouldFeedCorrectBaseQuantityIntoRecipeCost()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var baseUnit = await db.Units.SingleAsync(x => x.Id == 2);
        var ingredient = new Ingredient
        {
            Name = "Beef",
            BaseUnit = baseUnit,
            CreatedAtUtc = DateTime.UtcNow,
            StockBalance = new StockBalance
            {
                Quantity = 0,
                InventoryValue = 0,
                UpdatedAtUtc = DateTime.UtcNow
            }
        };
        var measurementUnit = new IngredientUnit
        {
            Ingredient = ingredient,
            Unit = baseUnit,
            IsPackaging = false,
            ConversionFactor = InventoryPrecision.QuantityScale,
            StockBalance = new IngredientStockBalance
            {
                Quantity = 0,
                UnassignedQuantity = 0,
                InventoryValue = 0,
                UpdatedAtUtc = DateTime.UtcNow
            }
        };
        var packagingUnit = new Unit
        {
            Name = "Half-kilogram bag",
            Symbol = "bag",
            IsSystem = false
        };
        var ingredientPackagingUnit = new IngredientUnit
        {
            Ingredient = ingredient,
            Unit = packagingUnit,
            IsPackaging = true,
            ConversionFactor = 500_000_000,
            StockBalance = new IngredientStockBalance
            {
                Quantity = 0,
                UnassignedQuantity = 0,
                InventoryValue = 0,
                UpdatedAtUtc = DateTime.UtcNow
            }
        };
        ingredient.Units.Add(measurementUnit);
        ingredient.Units.Add(ingredientPackagingUnit);
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();

        var inventory = new InventoryService(new UnitOfWork(db));
        var purchase = await inventory.PurchaseAsync(new PurchaseStockDto
        {
            IngredientId = ingredient.Id,
            Lines =
            [
                new PurchaseStockLineDto
                {
                    IngredientUnitId = ingredientPackagingUnit.Id,
                    PackageCount = 1,
                    TotalValue = 250m
                }
            ]
        });

        Assert.True(purchase.IsSuccess);
        Assert.Equal(500_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(25_000, ingredient.StockBalance.InventoryValue);

        var package = await db.StockPackages.SingleAsync();
        Assert.Equal(500_000_000, package.OriginalQuantity);
        Assert.Equal(500_000_000, package.RemainingQuantity);
        Assert.Equal(25_000, package.OriginalValue);
        Assert.Equal(25_000, package.RemainingValue);

        var menu = new MenuService(db);
        var item = await menu.SaveMenuItemAsync(new SaveMenuItemDto
        {
            Name = "Beef plate",
            PriceMinorUnits = 12_000
        });
        Assert.True(item.IsSuccess);

        var recipe = await menu.SaveRecipeAsync(new SaveRecipeDto
        {
            MenuItemId = item.Data!.Id,
            YieldServings = 1,
            Ingredients =
            [
                new RecipeIngredientInputDto
                {
                    IngredientId = ingredient.Id,
                    IngredientUnitId = measurementUnit.Id,
                    QuantityScaled = 100_000_000
                }
            ]
        });
        Assert.True(recipe.IsSuccess);

        var menuItem = (await menu.GetMenuAsync()).Data!.Single();
        Assert.Equal(5_000m, menuItem.RecipeCostMinorUnits);
        Assert.Equal(5_000m, menuItem.CostPerServingMinorUnits);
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
