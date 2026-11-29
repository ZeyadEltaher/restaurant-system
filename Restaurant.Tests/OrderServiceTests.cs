using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Implementations;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Implementations;

namespace Restaurant.Tests;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task SaveDraft_ShouldSnapshotItemNameAndPrice_AndCalculateTotal()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var item = new MenuItem { Name = "Burger", PriceMinorUnits = 12500, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();

        var service = new OrderService(db);
        var saved = await service.SaveDraftAsync(new SaveOrderDto {
            Type = 2, Lines = [new SaveOrderLineDto { MenuItemId = item.Id, Quantity = 2 }]
        });

        Assert.True(saved.IsSuccess);
        Assert.Equal(25000, saved.Data!.TotalMinorUnits);
        Assert.Equal("Burger", saved.Data.Lines.Single().MenuItemName);
        Assert.Equal(12500, saved.Data.Lines.Single().UnitPriceMinorUnits);

        item.Name = "Burger Deluxe";
        item.PriceMinorUnits = 16000;
        await db.SaveChangesAsync();

        var loaded = await service.GetOrdersAsync();
        var line = loaded.Data!.Single().Lines.Single();
        Assert.Equal("Burger", line.MenuItemName);
        Assert.Equal(12500, line.UnitPriceMinorUnits);
        Assert.Equal(25000, loaded.Data.Single().TotalMinorUnits);
    }

    [Fact]
    public async Task SaveDraft_ShouldRejectInactiveMenuItemsAndInvalidQuantities()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var item = new MenuItem { Name = "Soup", PriceMinorUnits = 5000, IsActive = false, CreatedAtUtc = DateTime.UtcNow };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        var service = new OrderService(db);

        var inactive = await service.SaveDraftAsync(new SaveOrderDto {
            Lines = [new SaveOrderLineDto { MenuItemId = item.Id, Quantity = 1 }]
        });
        var invalidQuantity = await service.SaveDraftAsync(new SaveOrderDto {
            Lines = [new SaveOrderLineDto { MenuItemId = item.Id, Quantity = 0 }]
        });

        Assert.False(inactive.IsSuccess);
        Assert.False(invalidQuantity.IsSuccess);
    }

    [Fact]
    public async Task Confirm_ShouldScaleRecipeByOrderedQuantity_AndConsumeOnlyRequiredIngredients()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var unit = new Unit { Name = "Gram", Symbol = "g", Dimension = UnitDimension.Mass, IsSystem = true };
        db.Units.Add(unit);
        var ingredient = new Ingredient { Name = "Beef", BaseUnit = unit, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.Ingredients.Add(ingredient);
        await db.SaveChangesAsync();
        var ingredientUnit = new IngredientUnit { IngredientId = ingredient.Id, UnitId = unit.Id, ConversionFactor = 1_000_000, IsPackaging = false };
        db.IngredientUnits.Add(ingredientUnit);
        var item = new MenuItem { Name = "Burger", PriceMinorUnits = 12500, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        db.Recipes.Add(new Recipe
        {
            MenuItemId = item.Id,
            YieldServings = 2,
            UpdatedAtUtc = DateTime.UtcNow,
            Ingredients = [new RecipeIngredient
            {
                IngredientId = ingredient.Id, IngredientUnitId = ingredientUnit.Id,
                QuantityBaseUnits = 5_000_000, UnitQuantityScaled = 5_000_000,
                ConversionFactorSnapshot = 1_000_000, IsOptional = false
            }]
        });
        await db.SaveChangesAsync();

        var inventory = new RecordingInventoryService();
        var service = new OrderService(db, inventory);
        var saved = await service.SaveDraftAsync(new SaveOrderDto
        {
            Lines = [new SaveOrderLineDto { MenuItemId = item.Id, Quantity = 3 }]
        });
        Assert.True(saved.IsSuccess);

        var confirmed = await service.TransitionAsync(saved.Data!.Id, "Confirmed");

        Assert.True(confirmed.IsSuccess);
        var consumption = Assert.Single(inventory.Consumptions);
        Assert.Equal(ingredient.Id, consumption.IngredientId);
        Assert.Equal(ingredientUnit.Id, consumption.IngredientUnitId);
        Assert.Equal(7.5m, consumption.BaseQuantity);
        Assert.Equal(saved.Data.Lines.Single().Id, consumption.OrderLineId);
        Assert.Contains("Order ", consumption.Notes);
        Assert.True((await service.GetOrdersAsync()).Data!.Single().InventoryTransactions.Count == 0);
    }

    [Fact]
    public async Task OrderLineConsumption_ShouldBeTraceableAndUniquePerIngredient()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var unit = new Unit { Name = "Gram", Symbol = "g", Dimension = UnitDimension.Mass, IsSystem = true };
        db.Units.Add(unit);
        var ingredient = new Ingredient { Name = "Rice", BaseUnit = unit, CreatedAtUtc = DateTime.UtcNow };
        db.Ingredients.Add(ingredient);
        var item = new MenuItem { Name = "Rice bowl", PriceMinorUnits = 5000, CreatedAtUtc = DateTime.UtcNow };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        var order = new RestaurantOrder
        {
            OrderNumber = "ORD-TEST-001", Status = OrderStatus.Confirmed, Type = OrderType.Takeaway,
            CreatedAtUtc = DateTime.UtcNow, UpdatedAtUtc = DateTime.UtcNow,
            Lines = [new RestaurantOrderLine { MenuItemId = item.Id, MenuItemNameSnapshot = item.Name,
                UnitPriceMinorUnitsSnapshot = item.PriceMinorUnits, Quantity = 1, LineTotalMinorUnits = item.PriceMinorUnits }]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var lineId = order.Lines.Single().Id;
        db.InventoryTransactions.Add(new InventoryTransaction
        {
            IngredientId = ingredient.Id, OrderLineId = lineId, Type = InventoryTransactionType.Consumption,
            QuantityDelta = -250_000, InventoryValueDelta = 0, CreatedAtUtc = DateTime.UtcNow,
            Notes = "Order ORD-TEST-001"
        });
        await db.SaveChangesAsync();

        var repository = new InventoryRepository(db);
        Assert.True(await repository.HasOrderLineConsumptionAsync(lineId, ingredient.Id));
        db.InventoryTransactions.Add(new InventoryTransaction
        {
            IngredientId = ingredient.Id, OrderLineId = lineId, Type = InventoryTransactionType.Consumption,
            QuantityDelta = -250_000, InventoryValueDelta = 0, CreatedAtUtc = DateTime.UtcNow
        });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Confirm_ShouldRejectMenuItemsWithoutRecipes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var item = new MenuItem { Name = "Tea", PriceMinorUnits = 2500, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        var service = new OrderService(db, new RecordingInventoryService());
        var saved = await service.SaveDraftAsync(new SaveOrderDto { Lines = [new SaveOrderLineDto { MenuItemId = item.Id, Quantity = 1 }] });

        var result = await service.TransitionAsync(saved.Data!.Id, "Confirmed");

        Assert.False(result.IsSuccess);
        Assert.Contains("no recipe", result.Message);
    }

    [Fact]
    public async Task Transition_ShouldEnforceLifecycle()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        await using var db = new ApplicationDbContext(options);
        await db.Database.EnsureCreatedAsync();
        var item = new MenuItem { Name = "Tea", PriceMinorUnits = 2500, IsActive = true, CreatedAtUtc = DateTime.UtcNow };
        db.MenuItems.Add(item);
        await db.SaveChangesAsync();
        db.Recipes.Add(new Recipe { MenuItemId = item.Id, YieldServings = 1, UpdatedAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var service = new OrderService(db, new RecordingInventoryService());
        var saved = await service.SaveDraftAsync(new SaveOrderDto {
            Lines = [new SaveOrderLineDto { MenuItemId = item.Id, Quantity = 1 }]
        });
        var id = saved.Data!.Id;

        Assert.False((await service.TransitionAsync(id, "Ready")).IsSuccess);
        Assert.True((await service.TransitionAsync(id, "Confirmed")).IsSuccess);
        Assert.True((await service.TransitionAsync(id, "Preparing")).IsSuccess);
        Assert.True((await service.TransitionAsync(id, "Ready")).IsSuccess);
        Assert.True((await service.TransitionAsync(id, "Completed")).IsSuccess);
        Assert.False((await service.TransitionAsync(id, "Cancelled")).IsSuccess);
    }

    private sealed class RecordingInventoryService : IInventoryService
    {
        public List<ConsumeIngredientDto> Consumptions { get; } = [];
        public Task<Result> OpenStockAsync(OpenStockDto dto) => Task.FromResult(Result.Success());
        public Task<Result> PurchaseAsync(PurchaseStockDto dto) => Task.FromResult(Result.Success());
        public Task<Result> AdjustmentInAsync(AdjustStockDto dto) => Task.FromResult(Result.Success());
        public Task<Result> AdjustmentOutAsync(AdjustStockDto dto) => Task.FromResult(Result.Success());
        public Task<Result> ConsumeAsync(ConsumeIngredientDto dto) { Consumptions.Add(dto); return Task.FromResult(Result.Success()); }
        public Task<Result> WasteAsync(WasteIngredientDto dto) => Task.FromResult(Result.Success());
        public Task<Result> PurchaseReturnAsync(PurchaseReturnDto dto) => Task.FromResult(Result.Success());
        public Task<Result<List<InventoryTransactionDto>>> GetTransactionsAsync(int ingredientId)
            => Task.FromResult(Result<List<InventoryTransactionDto>>.Success([]));
    }
}
