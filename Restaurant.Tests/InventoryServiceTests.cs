using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Implementations;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Implementations;

namespace Restaurant.Tests;

public class InventoryServiceTests
{
    [Fact]
    public async Task ConsumeAsync_ShouldDecreaseBothBalancesAndInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1m,
                Notes = "  Test consumption  "
            });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(1_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(10_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(0, ingredient.Units.Single(x => x.Id == database.IngredientUnitId).StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.Consumption, transaction.Type);
        Assert.Equal(-1_000_000, transaction.QuantityDelta);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(-10_000, transaction.InventoryValueDelta);
        Assert.Null(transaction.ConversionFactorSnapshot);
        Assert.Equal("Test consumption", transaction.Notes);
    }


    [Fact]
    public async Task ConsumeAsync_ShouldNotChangeOtherIngredientUnitValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 0.5m
            });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        var selectedUnit = ingredient.Units
            .Single(x => x.Id == database.IngredientUnitId);

        var otherUnit = ingredient.Units
            .Single(x => x.Id != database.IngredientUnitId);

        Assert.Equal(5_000, selectedUnit.StockBalance!.InventoryValue);
        Assert.Equal(10_000, otherUnit.StockBalance!.InventoryValue);

        Assert.Equal(
            15_000,
            ingredient.StockBalance!.InventoryValue);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRoundSelectedUnitQuantityAwayFromZero()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 0.000001m
            });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(1_999_999, ingredient.StockBalance!.Quantity);
        Assert.Equal(20_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            999_999,
            ingredient.Units
                .Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(-1, transaction.QuantityDelta);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(0, transaction.InventoryValueDelta);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRejectQuantityWithMoreThanSixDecimalPlacesWithoutChangingBalances()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1.0000001m
            });

        Assert.False(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(2_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(20_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            1_000_000,
            ingredient.Units
                .Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());
    }

    [Fact]
    public async Task ConsumeAsync_ShouldAllowNegativeStockAndNotNegativeInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 3m
            });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(-1_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(10_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(-2_000_000, ingredient.Units.Single(x => x.Id == database.IngredientUnitId).StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(-3_000_000, transaction.QuantityDelta);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(-10_000, transaction.InventoryValueDelta);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldDeductRemainingValueWhenStockIsFullyConsumed()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 2m
            });

        Assert.True(result.IsSuccess);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(0, balance.Quantity);
        Assert.Equal(10_000, balance.InventoryValue);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRejectInactiveIngredient()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000,
            isActive: false);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1m
            });

        Assert.False(result.IsSuccess);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRejectUnitThatDoesNotBelongToIngredient()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId + 100,
                BaseQuantity = 1m
            });

        Assert.False(result.IsSuccess);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());
    }


    [Fact]
    public async Task WasteAsync_ShouldDecreaseBothBalancesAndInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.WasteAsync(
            new WasteIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1m,
                Notes = "Test waste"
            });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(1_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(10_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(0, ingredient.Units.Single(x => x.Id == database.IngredientUnitId).StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.Waste, transaction.Type);
        Assert.Equal(-1_000_000, transaction.QuantityDelta);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(-10_000, transaction.InventoryValueDelta);
        Assert.Equal("Test waste", transaction.Notes);
    }

    [Fact]
    public async Task WasteAsync_ShouldAllowNegativeStockWithoutNegativeInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.WasteAsync(
            new WasteIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 3m
            });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(-1_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(10_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(-2_000_000, ingredient.Units.Single(x => x.Id == database.IngredientUnitId).StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.Waste, transaction.Type);
        Assert.Equal(-3_000_000, transaction.QuantityDelta);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(-10_000, transaction.InventoryValueDelta);
    }

    [Fact]
    public async Task WasteAsync_ShouldRejectQuantityWithMoreThanSixDecimalPlaces()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.WasteAsync(
            new WasteIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1.0000001m
            });

        Assert.False(result.IsSuccess);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(2_000_000, balance.Quantity);
        Assert.Equal(20_000, balance.InventoryValue);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());
    }

    [Fact]
    public async Task OpenStockAsync_ShouldRecordMultipleUnitsInOneOperation()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var baseIngredientUnitId = await database.Context.IngredientUnits
            .Where(x => x.IngredientId == database.IngredientId)
            .Where(x => x.UnitId == 2)
            .Select(x => x.Id)
            .SingleAsync();

        var result = await database.Service.OpenStockAsync(new OpenStockDto
        {
            IngredientId = database.IngredientId,
            Notes = "Initial stock",
            Lines =
            {
                new OpeningStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId,
                    OriginalQuantity = 3m,
                    RemainingQuantity = 3m,
                    TotalValue = 450m
                },
                new OpeningStockLineDto
{
                    IngredientUnitId = baseIngredientUnitId,
                    OriginalQuantity = 1m,
                    RemainingQuantity = 1m,
                    TotalValue = 50m
                }
            }
        });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(4_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(50_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            3_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(x => x.Id == baseIngredientUnitId)
                .StockBalance!.Quantity);

        var transactions = await database.Context.InventoryTransactions
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, x =>
            Assert.Equal(InventoryTransactionType.OpeningStock, x.Type));

        Assert.Equal(3_000_000, transactions[0].QuantityDelta);
        Assert.Equal(45_000, transactions[0].InventoryValueDelta);
        Assert.Equal(1_000_000, transactions[1].QuantityDelta);
        Assert.Equal(5_000, transactions[1].InventoryValueDelta);
        Assert.All(transactions, x => Assert.Equal("Initial stock", x.Notes));
    }

    [Fact]
    public async Task OpenStockAsync_ShouldRejectSecondOpeningWithoutChangingBalances()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var dto = new OpenStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new OpeningStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId,
                    OriginalQuantity = 2m,
                    RemainingQuantity = 2m,
                    TotalValue = 200m
                }
            }
        };

        var firstResult = await database.Service.OpenStockAsync(dto);
        var secondResult = await database.Service.OpenStockAsync(dto);

        Assert.True(firstResult.IsSuccess);
        Assert.False(secondResult.IsSuccess);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(2_000_000, balance.Quantity);
        Assert.Equal(20_000, balance.InventoryValue);

        Assert.Equal(
            1,
            await database.Context.InventoryTransactions.CountAsync());
    }

    [Fact]
    public async Task OpenStockAsync_ShouldRejectEntireOperationWhenOneLineIsInvalid()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var result = await database.Service.OpenStockAsync(new OpenStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new OpeningStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId,
                    OriginalQuantity = 3m,
                    RemainingQuantity = 3m,
                    TotalValue = 300m
                },
                new OpeningStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId + 100,
                    OriginalQuantity = 1m,
                    RemainingQuantity = 1m,
                    TotalValue = 100m
                }
            }
        });

        Assert.False(result.IsSuccess);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(0, balance.Quantity);
        Assert.Equal(0, balance.InventoryValue);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());

        var unitBalance = await database.Context.IngredientStockBalances
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(0, unitBalance.Quantity);
    }

    [Fact]
    public async Task PurchaseAsync_ShouldIncreaseBothBalancesAndInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var baseIngredientUnitId = await database.Context.IngredientUnits
            .Where(x => x.IngredientId == database.IngredientId)
            .Where(x => x.UnitId == 2)
            .Select(x => x.Id)
            .SingleAsync();

        var result = await database.Service.PurchaseAsync(new PurchaseStockDto
        {
            IngredientId = database.IngredientId,
            Notes = "Supplier purchase",
            Lines =
            {
                new PurchaseStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId,
                    PackageCount = 1,
                    PackageQuantity = 3m,
                    TotalValue = 450m
                },
                new PurchaseStockLineDto
{
                    IngredientUnitId = baseIngredientUnitId,
                    PackageCount = 1,
                    PackageQuantity = 1m,
                    TotalValue = 50m
                }
            }
        });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(6_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(70_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            4_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(x => x.Id == baseIngredientUnitId)
                .StockBalance!.Quantity);

        var transactions = await database.Context.InventoryTransactions
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, x =>
            Assert.Equal(InventoryTransactionType.Purchase, x.Type));

        Assert.Equal(3_000_000, transactions[0].QuantityDelta);
        Assert.Equal(45_000, transactions[0].InventoryValueDelta);
        Assert.Equal(1_000_000, transactions[1].QuantityDelta);
        Assert.Equal(5_000, transactions[1].InventoryValueDelta);
        Assert.All(transactions, x => Assert.Equal("Supplier purchase", x.Notes));
    }

    [Fact]
    public async Task PurchaseAsync_ShouldAddFullPurchaseWhenExistingStockIsNegative()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: -2_000_000,
            unitStockQuantity: -1_000_000,
            inventoryValue: 0);

        var result = await database.Service.PurchaseAsync(new PurchaseStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new PurchaseStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId,
                    PackageCount = 1,
                    PackageQuantity = 3m,
                    TotalValue = 450m
                }
            }
        });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(1_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(45_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            2_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.Purchase, transaction.Type);
        Assert.Equal(3_000_000, transaction.QuantityDelta);
        Assert.Equal(45_000, transaction.InventoryValueDelta);
    }

    [Fact]
    public async Task PurchaseAsync_ShouldRejectEntireOperationWhenOneLineIsInvalid()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.PurchaseAsync(new PurchaseStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new PurchaseStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId,
                    PackageCount = 1,
                    PackageQuantity = 3m,
                    TotalValue = 300m
                },
                new PurchaseStockLineDto
{
                    IngredientUnitId = database.IngredientUnitId + 100,
                    PackageCount = 1,
                    PackageQuantity = 1m,
                    TotalValue = 100m
                }
            }
        });

        Assert.False(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(2_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(20_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());
    }

    [Fact]
    public async Task AdjustmentInAsync_ShouldIncreaseBothBalancesWithoutChangingInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.AdjustmentInAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Notes = "Physical stock correction",
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    Quantity = 2m
                }
            }
        });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(4_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(20_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            3_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.AdjustmentIn, transaction.Type);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(2_000_000, transaction.QuantityDelta);
        Assert.Equal(0, transaction.InventoryValueDelta);
        Assert.Equal("Physical stock correction", transaction.Notes);
    }

    [Fact]
    public async Task AdjustmentOutAsync_ShouldAllowNegativeStockWithoutChangingInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.AdjustmentOutAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    Quantity = 2m
                }
            }
        });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(0, ingredient.StockBalance!.Quantity);
        Assert.Equal(20_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            -1_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.AdjustmentOut, transaction.Type);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(-2_000_000, transaction.QuantityDelta);
        Assert.Equal(0, transaction.InventoryValueDelta);
    }

    [Fact]
    public async Task AdjustmentInAsync_ShouldRejectEntireOperationWhenOneLineIsInvalid()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var result = await database.Service.AdjustmentInAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    Quantity = 2m
                },
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId + 100,
                    Quantity = 1m
                }
            }
        });

        Assert.False(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(2_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(20_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Empty(
            await database.Context.InventoryTransactions.ToListAsync());
    }


    [Fact]
    public async Task ConsumeAsync_ShouldConsumeOldestOpenedPackagesBeforeUnopenedPackages()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 3_000_000,
            unitStockQuantity: 3_000_000,
            inventoryValue: 30_000);

        var now = DateTime.UtcNow;

        var openedOldest = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 500_000,
            originalValue: 10_000,
            remainingValue: 5_000,
            status: PackageStatus.Opened,
            createdAtUtc: now.AddMinutes(-30));

        var openedNewest = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 500_000,
            originalValue: 10_000,
            remainingValue: 5_000,
            status: PackageStatus.Opened,
            createdAtUtc: now.AddMinutes(-20));

        var unopened = await database.AddPackageAsync(
            originalQuantity: 2_000_000,
            remainingQuantity: 2_000_000,
            originalValue: 20_000,
            remainingValue: 20_000,
            status: PackageStatus.Unopened,
            createdAtUtc: now.AddMinutes(-40));

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 0.75m
            });

        Assert.True(result.IsSuccess);

        var packages = await database.Context.Set<StockPackage>()
            .ToDictionaryAsync(x => x.Id);

        Assert.Equal(0, packages[openedOldest.Id].RemainingQuantity);
        Assert.Equal(PackageStatus.Empty, packages[openedOldest.Id].Status);
        Assert.Equal(0, packages[openedOldest.Id].RemainingValue);

        Assert.Equal(250_000, packages[openedNewest.Id].RemainingQuantity);
        Assert.Equal(PackageStatus.Opened, packages[openedNewest.Id].Status);
        Assert.Equal(2_500, packages[openedNewest.Id].RemainingValue);

        Assert.Equal(2_000_000, packages[unopened.Id].RemainingQuantity);
        Assert.Equal(PackageStatus.Unopened, packages[unopened.Id].Status);
        Assert.Equal(20_000, packages[unopened.Id].RemainingValue);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .OrderByDescending(x => x.Id)
            .FirstAsync(x => x.Type == InventoryTransactionType.Consumption);

        Assert.Equal(-750_000, transaction.QuantityDelta);
        Assert.Equal(-7_500, transaction.InventoryValueDelta);

        Assert.Equal(2, transaction.PackageMovements.Count);

        var movements = transaction.PackageMovements
            .OrderBy(x => x.StockPackageId)
            .ToList();

        Assert.Equal(openedOldest.Id, movements[0].StockPackageId);
        Assert.Equal(-500_000, movements[0].QuantityDelta);
        Assert.Equal(-5_000, movements[0].InventoryValueDelta);

        Assert.Equal(openedNewest.Id, movements[1].StockPackageId);
        Assert.Equal(-250_000, movements[1].QuantityDelta);
        Assert.Equal(-2_500, movements[1].InventoryValueDelta);

        var unitBalance = await database.Context.Set<IngredientStockBalance>()
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(2_250_000, unitBalance.Quantity);
        Assert.Equal(0, unitBalance.UnassignedQuantity);

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(2_250_000, stockBalance.Quantity);
        Assert.Equal(22_500, stockBalance.InventoryValue);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRecordPackageShortageAsNegativeUnassignedQuantity()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 500_000,
            unitStockQuantity: 500_000,
            inventoryValue: 5_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 500_000,
            originalValue: 10_000,
            remainingValue: 5_000,
            status: PackageStatus.Opened,
            createdAtUtc: DateTime.UtcNow);

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 0.75m
            });

        Assert.True(result.IsSuccess);

        var updatedPackage = await database.Context.Set<StockPackage>()
            .SingleAsync(x => x.Id == package.Id);

        Assert.Equal(0, updatedPackage.RemainingQuantity);
        Assert.Equal(0, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Empty, updatedPackage.Status);

        var unitBalance = await database.Context.Set<IngredientStockBalance>()
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(-250_000, unitBalance.Quantity);
        Assert.Equal(-250_000, unitBalance.UnassignedQuantity);

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(-250_000, stockBalance.Quantity);
        Assert.Equal(0, stockBalance.InventoryValue);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .FirstAsync(x => x.Type == InventoryTransactionType.Consumption);

        Assert.Equal(-750_000, transaction.QuantityDelta);
        Assert.Equal(-5_000, transaction.InventoryValueDelta);

        var movement = Assert.Single(transaction.PackageMovements);

        Assert.Equal(package.Id, movement.StockPackageId);
        Assert.Equal(-500_000, movement.QuantityDelta);
        Assert.Equal(-5_000, movement.InventoryValueDelta);
    }


    [Fact]
    public async Task WasteAsync_ShouldConsumePackagesAndRecordWasteTransaction()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 10_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 10_000,
            remainingValue: 10_000,
            status: PackageStatus.Unopened,
            createdAtUtc: DateTime.UtcNow);

        var result = await database.Service.WasteAsync(
            new WasteIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 0.25m
            });

        Assert.True(result.IsSuccess);

        var updatedPackage = await database.Context.Set<StockPackage>()
            .SingleAsync(x => x.Id == package.Id);

        Assert.Equal(750_000, updatedPackage.RemainingQuantity);
        Assert.Equal(7_500, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, updatedPackage.Status);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.Waste);

        Assert.Equal(-250_000, transaction.QuantityDelta);
        Assert.Equal(-2_500, transaction.InventoryValueDelta);

        var movement = Assert.Single(transaction.PackageMovements);

        Assert.Equal(package.Id, movement.StockPackageId);
        Assert.Equal(-250_000, movement.QuantityDelta);
        Assert.Equal(-2_500, movement.InventoryValueDelta);

        var unitBalance = await database.Context.Set<IngredientStockBalance>()
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(750_000, unitBalance.Quantity);
        Assert.Equal(0, unitBalance.UnassignedQuantity);

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(750_000, stockBalance.Quantity);
        Assert.Equal(7_500, stockBalance.InventoryValue);
    }

    [Fact]
    public async Task Adjustments_ShouldChangeUnassignedQuantityWithoutChangingPackages()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 10_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 10_000,
            remainingValue: 10_000,
            status: PackageStatus.Unopened,
            createdAtUtc: DateTime.UtcNow);

        var adjustmentIn = await database.Service.AdjustmentInAsync(
            new AdjustStockDto
            {
                IngredientId = database.IngredientId,
                Lines =
                {
                    new AdjustmentStockLineDto
                    {
                        IngredientUnitId = database.IngredientUnitId,
                        Quantity = 0.25m
                    }
                }
            });

        Assert.True(adjustmentIn.IsSuccess);

        var adjustmentOut = await database.Service.AdjustmentOutAsync(
            new AdjustStockDto
            {
                IngredientId = database.IngredientId,
                Lines =
                {
                    new AdjustmentStockLineDto
                    {
                        IngredientUnitId = database.IngredientUnitId,
                        Quantity = 0.5m
                    }
                }
            });

        Assert.True(adjustmentOut.IsSuccess);

        var updatedPackage = await database.Context.Set<StockPackage>()
            .SingleAsync(x => x.Id == package.Id);

        Assert.Equal(1_000_000, updatedPackage.RemainingQuantity);
        Assert.Equal(10_000, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Unopened, updatedPackage.Status);

        var unitBalance = await database.Context.Set<IngredientStockBalance>()
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(750_000, unitBalance.Quantity);
        Assert.Equal(-250_000, unitBalance.UnassignedQuantity);

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(750_000, stockBalance.Quantity);
        Assert.Equal(10_000, stockBalance.InventoryValue);

        var transactions = await database.Context.InventoryTransactions
            .Where(x =>
                x.Type == InventoryTransactionType.AdjustmentIn ||
                x.Type == InventoryTransactionType.AdjustmentOut)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);

        Assert.Equal(
            InventoryTransactionType.AdjustmentIn,
            transactions[0].Type);
        Assert.Equal(250_000, transactions[0].QuantityDelta);
        Assert.Equal(0, transactions[0].InventoryValueDelta);

        Assert.Equal(
            InventoryTransactionType.AdjustmentOut,
            transactions[1].Type);
        Assert.Equal(-500_000, transactions[1].QuantityDelta);
        Assert.Equal(0, transactions[1].InventoryValueDelta);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRedistributePackageValueWhenEarlierPackageHitsCap()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_500_000,
            unitStockQuantity: 1_500_000,
            inventoryValue: 12_000);

        var now = DateTime.UtcNow;

        var openedPackage = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 500_000,
            originalValue: 2_000,
            remainingValue: 1_000,
            status: PackageStatus.Opened,
            createdAtUtc: now.AddMinutes(-20));

        var unopenedPackage = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 9_000,
            remainingValue: 9_000,
            status: PackageStatus.Unopened,
            createdAtUtc: now.AddMinutes(-10));

        var result = await database.Service.ConsumeAsync(
            new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1m
            });

        Assert.True(result.IsSuccess);

        var packages = await database.Context.Set<StockPackage>()
            .ToDictionaryAsync(x => x.Id);

        Assert.Equal(0, packages[openedPackage.Id].RemainingQuantity);
        Assert.Equal(0, packages[openedPackage.Id].RemainingValue);
        Assert.Equal(PackageStatus.Empty, packages[openedPackage.Id].Status);

        Assert.Equal(500_000, packages[unopenedPackage.Id].RemainingQuantity);
        Assert.Equal(2_000, packages[unopenedPackage.Id].RemainingValue);
        Assert.Equal(PackageStatus.Opened, packages[unopenedPackage.Id].Status);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.Consumption);

        Assert.Equal(-1_000_000, transaction.QuantityDelta);
        Assert.Equal(-8_000, transaction.InventoryValueDelta);

        var movements = transaction.PackageMovements
            .ToDictionary(x => x.StockPackageId);

        Assert.Equal(-1_000, movements[openedPackage.Id].InventoryValueDelta);
        Assert.Equal(-7_000, movements[unopenedPackage.Id].InventoryValueDelta);

        Assert.Equal(
            -8_000,
            transaction.PackageMovements.Sum(x => x.InventoryValueDelta));

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(500_000, stockBalance.Quantity);
        Assert.Equal(4_000, stockBalance.InventoryValue);
    }


    [Fact]
    public async Task OpenStockAsync_ShouldCreatePackagesAndCalculateRemainingValues()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var result = await database.Service.OpenStockAsync(
            new OpenStockDto
            {
                IngredientId = database.IngredientId,
                Lines =
                [
                    new OpeningStockLineDto
                    {
                        IngredientUnitId = database.IngredientUnitId,
                        OriginalQuantity = 1m,
                        RemainingQuantity = 0.4m,
                        TotalValue = 10m
                    },
                    new OpeningStockLineDto
                    {
                        IngredientUnitId = database.IngredientUnitId,
                        OriginalQuantity = 1m,
                        RemainingQuantity = 1m,
                        TotalValue = 20m
                    }
                ]
            });

        Assert.True(result.IsSuccess);

        var packages = await database.Context.Set<StockPackage>()
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, packages.Count);

        Assert.Equal(1_000_000, packages[0].OriginalQuantity);
        Assert.Equal(400_000, packages[0].RemainingQuantity);
        Assert.Equal(1_000, packages[0].OriginalValue);
        Assert.Equal(400, packages[0].RemainingValue);
        Assert.Equal(PackageStatus.Opened, packages[0].Status);

        Assert.Equal(1_000_000, packages[1].OriginalQuantity);
        Assert.Equal(1_000_000, packages[1].RemainingQuantity);
        Assert.Equal(2_000, packages[1].OriginalValue);
        Assert.Equal(2_000, packages[1].RemainingValue);
        Assert.Equal(PackageStatus.Unopened, packages[1].Status);

        Assert.All(packages, package =>
        {
            Assert.Equal(database.IngredientUnitId, package.IngredientUnitId);
            Assert.True(package.CreatedFromTransactionId > 0);
        });

        var transactions = await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.OpeningStock)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.Equal(400_000, transactions[0].QuantityDelta);
        Assert.Equal(400, transactions[0].InventoryValueDelta);
        Assert.Equal(1_000_000, transactions[1].QuantityDelta);
        Assert.Equal(2_000, transactions[1].InventoryValueDelta);

        var unitBalance = await database.Context.Set<IngredientStockBalance>()
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(1_400_000, unitBalance.Quantity);
        Assert.Equal(0, unitBalance.UnassignedQuantity);

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(1_400_000, stockBalance.Quantity);
        Assert.Equal(2_400, stockBalance.InventoryValue);
    }

    [Fact]
    public async Task PurchaseAsync_ShouldSplitTotalValueAcrossPackagesExactly()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var result = await database.Service.PurchaseAsync(
            new PurchaseStockDto
            {
                IngredientId = database.IngredientId,
                Lines =
                [
                    new PurchaseStockLineDto
                    {
                        IngredientUnitId = database.IngredientUnitId,
                        PackageCount = 3,
                        PackageQuantity = 0.5m,
                        TotalValue = 10.01m
                    }
                ]
            });

        Assert.True(result.IsSuccess);

        var packages = await database.Context.Set<StockPackage>()
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(3, packages.Count);

        Assert.All(packages, package =>
        {
            Assert.Equal(500_000, package.OriginalQuantity);
            Assert.Equal(500_000, package.RemainingQuantity);
            Assert.Equal(PackageStatus.Unopened, package.Status);
            Assert.Equal(database.IngredientUnitId, package.IngredientUnitId);
            Assert.True(package.CreatedFromTransactionId > 0);
        });

        Assert.Equal(
            new long[] { 334, 334, 333 },
            packages.Select(x => x.OriginalValue).ToArray());

        Assert.Equal(
            new long[] { 334, 334, 333 },
            packages.Select(x => x.RemainingValue).ToArray());

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.CreatedPackages)
            .SingleAsync(x => x.Type == InventoryTransactionType.Purchase);

        Assert.Equal(1_500_000, transaction.QuantityDelta);
        Assert.Equal(1_001, transaction.InventoryValueDelta);
        Assert.Equal(3, transaction.CreatedPackages.Count);

        var unitBalance = await database.Context.Set<IngredientStockBalance>()
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(1_500_000, unitBalance.Quantity);
        Assert.Equal(0, unitBalance.UnassignedQuantity);

        var stockBalance = await database.Context.Set<StockBalance>()
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(1_500_000, stockBalance.Quantity);
        Assert.Equal(1_001, stockBalance.InventoryValue);

        Assert.Equal(
            stockBalance.InventoryValue,
            packages.Sum(x => x.RemainingValue));
    }


    [Fact]
    public async Task PurchaseReturnAsync_ShouldReturnEntireRemainingPackageAndUpdateBothBalances()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 600_000,
            originalValue: 10_000,
            remainingValue: 6_000,
            status: PackageStatus.Opened,
            createdAtUtc: DateTime.UtcNow);

        var result = await database.Service.PurchaseReturnAsync(
            new PurchaseReturnDto
            {
                IngredientId = database.IngredientId,
                StockPackageId = package.Id,
                Notes = "Returned to supplier"
            });

        Assert.True(result.IsSuccess);

        var updatedPackage = await database.Context.Set<StockPackage>()
            .SingleAsync(x => x.Id == package.Id);

        Assert.Equal(0, updatedPackage.RemainingQuantity);
        Assert.Equal(0, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Returned, updatedPackage.Status);

        Assert.Equal(1_000_000, updatedPackage.OriginalQuantity);
        Assert.Equal(10_000, updatedPackage.OriginalValue);

        var unitBalance = await database.Context.IngredientStockBalances
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(400_000, unitBalance.Quantity);
        Assert.Equal(4_000, unitBalance.InventoryValue);

        var aggregateBalance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(1_400_000, aggregateBalance.Quantity);
        Assert.Equal(14_000, aggregateBalance.InventoryValue);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.PurchaseReturn);

        Assert.Equal(-600_000, transaction.QuantityDelta);
        Assert.Equal(-6_000, transaction.InventoryValueDelta);
        Assert.Equal("Returned to supplier", transaction.Notes);

        var movement = Assert.Single(transaction.PackageMovements);

        Assert.Equal(package.Id, movement.StockPackageId);
        Assert.Equal(-600_000, movement.QuantityDelta);
        Assert.Equal(-6_000, movement.InventoryValueDelta);
    }

    [Fact]
    public async Task PurchaseReturnAsync_ShouldRejectPackageThatWasAlreadyReturned()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 0,
            originalValue: 10_000,
            remainingValue: 0,
            status: PackageStatus.Returned,
            createdAtUtc: DateTime.UtcNow);

        var result = await database.Service.PurchaseReturnAsync(
            new PurchaseReturnDto
            {
                IngredientId = database.IngredientId,
                StockPackageId = package.Id
            });

        Assert.False(result.IsSuccess);

        Assert.Empty(await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.PurchaseReturn)
            .ToListAsync());
    }

private sealed class TestDatabase : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;

        public ApplicationDbContext Context { get; }
        public InventoryService Service { get; }

        public int IngredientId { get; private set; }
        public int IngredientUnitId { get; private set; }

        private TestDatabase(
            SqliteConnection connection,
            ApplicationDbContext context)
        {
            _connection = connection;
            Context = context;
            Service = new InventoryService(new UnitOfWork(context));
        }

        public static async Task<TestDatabase> CreateAsync(
            long stockQuantity,
            long unitStockQuantity,
            long inventoryValue,
            bool isActive = true)
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(connection)
                .Options;

            var context = new ApplicationDbContext(options);

            await context.Database.EnsureCreatedAsync();

            var now = DateTime.UtcNow;

            var baseUnit = await context.Units
                .SingleAsync(x => x.Id == 2);

            var selectedUnit = new Unit
            {
                Name = "Test Pack",
                Symbol = "tpk",
                Dimension = null,
                IsSystem = false
            };

            var selectedUnitInventoryValue = stockQuantity > 0
                ? (long)((Int128)inventoryValue * unitStockQuantity / stockQuantity)
                : 0;

            var baseUnitInventoryValue =
                inventoryValue - selectedUnitInventoryValue;

            var ingredient = new Ingredient
            {
                Name = "Test Ingredient",
                BaseUnit = baseUnit,
                IsActive = isActive,
                CreatedAtUtc = now,
                StockBalance = new StockBalance
                {
                    Quantity = stockQuantity,
                    InventoryValue = inventoryValue,
                    UpdatedAtUtc = now
                }
            };

            var baseIngredientUnit = new IngredientUnit
            {
                Ingredient = ingredient,
                Unit = baseUnit,
                IsPackaging = true,
                ConversionFactor = InventoryPrecision.QuantityScale,
                StockBalance = new IngredientStockBalance
                {
                    Quantity = 0,
                    UnassignedQuantity = 0,
                    InventoryValue = baseUnitInventoryValue,
                    UpdatedAtUtc = now
                }
            };

            var selectedIngredientUnit = new IngredientUnit
            {
                Ingredient = ingredient,
                Unit = selectedUnit,
                IsPackaging = true,
                ConversionFactor = 2 * InventoryPrecision.QuantityScale,
                StockBalance = new IngredientStockBalance
                {
                    Quantity = unitStockQuantity,
                    UnassignedQuantity = 0,
                    InventoryValue = selectedUnitInventoryValue,
                    UpdatedAtUtc = now
                }
            };

            ingredient.Units.Add(baseIngredientUnit);
            ingredient.Units.Add(selectedIngredientUnit);

            context.Ingredients.Add(ingredient);

            await context.SaveChangesAsync();

            return new TestDatabase(connection, context)
            {
                IngredientId = ingredient.Id,
                IngredientUnitId = selectedIngredientUnit.Id
            };
        }


        public async Task<StockPackage> AddPackageAsync(
            long originalQuantity,
            long remainingQuantity,
            long originalValue,
            long remainingValue,
            PackageStatus status,
            DateTime createdAtUtc)
        {
            var creationTransaction = new InventoryTransaction
            {
                IngredientId = IngredientId,
                IngredientUnitId = IngredientUnitId,
                Type = InventoryTransactionType.OpeningStock,
                QuantityDelta = originalQuantity,
                InventoryValueDelta = originalValue,
                CreatedAtUtc = createdAtUtc
            };

            Context.InventoryTransactions.Add(creationTransaction);
            await Context.SaveChangesAsync();

            var package = new StockPackage
            {
                IngredientUnitId = IngredientUnitId,
                CreatedFromTransactionId = creationTransaction.Id,
                CreatedFromTransaction = creationTransaction,
                OriginalQuantity = originalQuantity,
                RemainingQuantity = remainingQuantity,
                OriginalValue = originalValue,
                RemainingValue = remainingValue,
                Status = status,
                CreatedAtUtc = createdAtUtc
            };

            Context.Add(package);
            await Context.SaveChangesAsync();

            return package;
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }
}
