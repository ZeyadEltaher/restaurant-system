using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Implementations;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Implementations;

namespace Restaurant.Tests;

public partial class InventoryServiceTests
{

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
                IngredientUnitId = database.BaseIngredientUnitId,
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
            .SingleAsync(x => x.Type == InventoryTransactionType.Consumption);

        Assert.Equal(-1, transaction.QuantityDelta);
        Assert.Equal(-1, transaction.UnitQuantityDelta);
        Assert.Equal(InventoryPrecision.QuantityScale, transaction.ConversionFactorSnapshot);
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
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());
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
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());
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
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());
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

        Assert.Equal(4_000_000, balance.Quantity);
        Assert.Equal(20_000, balance.InventoryValue);

        Assert.Empty(
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());
    }

    [Fact]
    public async Task OpenStockAsync_ShouldRecordMultipleUnitsInOneOperation()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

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
                    IngredientUnitId = database.SecondaryPackagingIngredientUnitId,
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

        Assert.Equal(7_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(50_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            6_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(
                x => x.Id == database.SecondaryPackagingIngredientUnitId)
                .StockBalance!.Quantity);

        var transactions = await database.Context.InventoryTransactions
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, x =>
            Assert.Equal(InventoryTransactionType.OpeningStock, x.Type));

        Assert.Equal(6_000_000, transactions[0].QuantityDelta);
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

        Assert.Equal(4_000_000, balance.Quantity);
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
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());

        var unitBalance = await database.Context.IngredientStockBalances
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);

        Assert.Equal(0, unitBalance.Quantity);
    }

    [Fact]
    public async Task OpenStockAsync_ShouldMarkOpeningAsRecordedWhenAllLinesAreEmpty()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var dto = new OpenStockDto
        {
            IngredientId = database.IngredientId,
            Notes = "Initial stock, currently empty",
            Lines =
            {
                new OpeningStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    OriginalQuantity = 2m,
                    RemainingQuantity = 0m,
                    TotalValue = 25m
                }
            }
        };

        var firstResult = await database.Service.OpenStockAsync(dto);
        Assert.True(firstResult.IsSuccess);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(0, balance.Quantity);
        Assert.Equal(0, balance.InventoryValue);

        var unitBalance = await database.Context.IngredientStockBalances
            .SingleAsync(x => x.IngredientUnitId == database.IngredientUnitId);
        Assert.Equal(0, unitBalance.Quantity);
        Assert.Equal(0, unitBalance.InventoryValue);

        Assert.Empty(await database.Context.StockPackages.ToListAsync());

        var ingredientRecord = await database.Context.Ingredients
            .SingleAsync(x => x.Id == database.IngredientId);
        Assert.True(ingredientRecord.OpeningStockRecorded);
        Assert.Empty(await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.OpeningStock)
            .ToListAsync());

        var secondResult = await database.Service.OpenStockAsync(dto);
        Assert.False(secondResult.IsSuccess);
        Assert.Contains("already been recorded", secondResult.Message);
        Assert.Empty(await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.OpeningStock)
            .ToListAsync());
    }

    [Fact]
    public async Task PurchaseAsync_ShouldIncreaseBothBalancesAndInventoryValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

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
                    TotalValue = 450m
                },
                new PurchaseStockLineDto
{
                    IngredientUnitId = database.SecondaryPackagingIngredientUnitId,
                    PackageCount = 1,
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

        Assert.Equal(5_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(70_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            3_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(
                x => x.Id == database.SecondaryPackagingIngredientUnitId)
                .StockBalance!.Quantity);

        var transactions = await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.Purchase)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.All(transactions, x =>
            Assert.Equal(InventoryTransactionType.Purchase, x.Type));

        Assert.Equal(2_000_000, transactions[0].QuantityDelta);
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

        Assert.Equal(0, ingredient.StockBalance!.Quantity);
        Assert.Equal(45_000, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            1_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync(x => x.Type == InventoryTransactionType.Purchase);

        Assert.Equal(InventoryTransactionType.Purchase, transaction.Type);
        Assert.Equal(2_000_000, transaction.QuantityDelta);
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
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());
    }

    [Fact]
    public async Task AdjustmentInAsync_ShouldIncreaseCurrentPackageAndApplyManualValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 20_000,
            remainingValue: 20_000,
            status: PackageStatus.Unopened,
            createdAtUtc: DateTime.UtcNow);

        var result = await database.Service.AdjustmentInAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Notes = "Physical stock correction",
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.BaseIngredientUnitId,
                    Quantity = 2m,
                    ManualValue = 5m
                }
            }
        });

        Assert.True(result.IsSuccess);
        await AssertInvariantsAsync(database);

        var updatedPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == package.Id);
        Assert.Equal(3_000_000, updatedPackage.RemainingQuantity);
        Assert.Equal(20_500, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, updatedPackage.Status);

        var aggregate = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(4_000_000, aggregate.Quantity);
        Assert.Equal(20_500, aggregate.InventoryValue);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.AdjustmentIn);
        Assert.Equal(2_000_000, transaction.QuantityDelta);
        Assert.Equal(500, transaction.InventoryValueDelta);
        Assert.Equal(2_000_000, transaction.UnitQuantityDelta);
        var movement = Assert.Single(transaction.PackageMovements);
        Assert.Equal(package.Id, movement.StockPackageId);
        Assert.Equal(2_000_000, movement.QuantityDelta);
        Assert.Equal(500, movement.InventoryValueDelta);
    }

    [Fact]
    public async Task AdjustmentOutAsync_ShouldKeepShortageOnCurrentPackageAndValueOnlyPositiveStock()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 20_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 20_000,
            remainingValue: 20_000,
            status: PackageStatus.Unopened,
            createdAtUtc: DateTime.UtcNow);

        var result = await database.Service.AdjustmentOutAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.BaseIngredientUnitId,
                    Quantity = 2m
                }
            }
        });

        Assert.True(result.IsSuccess);
        await AssertInvariantsAsync(database);

        var updatedPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == package.Id);
        Assert.Equal(-1_000_000, updatedPackage.RemainingQuantity);
        Assert.Equal(0, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, updatedPackage.Status);

        var aggregate = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(0, aggregate.Quantity);
        Assert.Equal(0, aggregate.InventoryValue);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.AdjustmentOut);
        Assert.Equal(-2_000_000, transaction.QuantityDelta);
        Assert.Equal(-20_000, transaction.InventoryValueDelta);
        var movement = Assert.Single(transaction.PackageMovements);
        Assert.Equal(package.Id, movement.StockPackageId);
        Assert.Equal(-2_000_000, movement.QuantityDelta);
        Assert.Equal(-20_000, movement.InventoryValueDelta);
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
                    IngredientUnitId = database.BaseIngredientUnitId,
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
            await database.Context.InventoryTransactions
                .Where(x => x.Type != InventoryTransactionType.BalanceReset)
                .ToListAsync());
    }


    [Fact]
    public async Task ConsumeAsync_ShouldUseOnlyTheSelectedCurrentPackage()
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
        var selected = await database.AddPackageAsync(
            originalQuantity: 2_000_000,
            remainingQuantity: 2_000_000,
            originalValue: 20_000,
            remainingValue: 20_000,
            status: PackageStatus.Unopened,
            createdAtUtc: now.AddMinutes(-40));

        var result = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.BaseIngredientUnitId,
            BaseQuantity = 0.75m
        });

        Assert.True(result.IsSuccess);
        await AssertInvariantsAsync(database);

        var packages = await database.Context.StockPackages.ToDictionaryAsync(x => x.Id);
        Assert.Equal(500_000, packages[openedOldest.Id].RemainingQuantity);
        Assert.Equal(500_000, packages[openedNewest.Id].RemainingQuantity);
        Assert.Equal(1_250_000, packages[selected.Id].RemainingQuantity);
        Assert.Equal(12_500, packages[selected.Id].RemainingValue);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.Consumption);
        var movement = Assert.Single(transaction.PackageMovements);
        Assert.Equal(selected.Id, movement.StockPackageId);
        Assert.Equal(-750_000, movement.QuantityDelta);
        Assert.Equal(-7_500, movement.InventoryValueDelta);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldKeepRepeatedShortagesOnTheSamePackageAtZeroCost()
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

        var first = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.BaseIngredientUnitId,
            BaseQuantity = 0.75m
        });
        var second = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.BaseIngredientUnitId,
            BaseQuantity = 0.25m
        });

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        await AssertInvariantsAsync(database);

        var updatedPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == package.Id);
        Assert.Equal(-500_000, updatedPackage.RemainingQuantity);
        Assert.Equal(0, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, updatedPackage.Status);

        var transactions = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .Where(x => x.Type == InventoryTransactionType.Consumption)
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.Equal(2, transactions.Count);
        Assert.Equal(-5_000, transactions[0].InventoryValueDelta);
        Assert.Equal(0, transactions[1].InventoryValueDelta);
        Assert.All(transactions, transaction =>
        {
            var movement = Assert.Single(transaction.PackageMovements);
            Assert.Equal(package.Id, movement.StockPackageId);
        });

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(-500_000, balance.Quantity);
        Assert.Equal(0, balance.InventoryValue);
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
                IngredientUnitId = database.BaseIngredientUnitId,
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
    public async Task Adjustments_ShouldUpdateCurrentPackageAndPreserveManualValue()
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

        var adjustmentIn = await database.Service.AdjustmentInAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.BaseIngredientUnitId,
                    Quantity = 0.25m,
                    ManualValue = 2.50m
                }
            }
        });
        Assert.True(adjustmentIn.IsSuccess);

        var adjustmentOut = await database.Service.AdjustmentOutAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.BaseIngredientUnitId,
                    Quantity = 0.5m
                }
            }
        });
        Assert.True(adjustmentOut.IsSuccess);
        await AssertInvariantsAsync(database);

        var updatedPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == package.Id);
        Assert.Equal(750_000, updatedPackage.RemainingQuantity);
        Assert.Equal(6_150, updatedPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, updatedPackage.Status);

        var transactions = await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.AdjustmentIn ||
                        x.Type == InventoryTransactionType.AdjustmentOut)
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.Equal(2, transactions.Count);
        Assert.Equal(250_000, transactions[0].QuantityDelta);
        Assert.Equal(250, transactions[0].InventoryValueDelta);
        Assert.Equal(-500_000, transactions[1].QuantityDelta);
        Assert.Equal(-4_100, transactions[1].InventoryValueDelta);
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
    public async Task PurchaseAsync_ShouldConvertConfiguredHalfKilogramPackageToBaseUnits()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var unit = await database.Context.IngredientUnits
            .SingleAsync(x => x.Id == database.IngredientUnitId);
        unit.ConversionFactor = 500_000_000;
        await database.Context.SaveChangesAsync();

        var result = await database.Service.PurchaseAsync(new PurchaseStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            [
                new PurchaseStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    PackageCount = 1,
                    TotalValue = 250m
                }
            ]
        });

        Assert.True(result.IsSuccess);

        var package = await database.Context.StockPackages.SingleAsync();
        Assert.Equal(500_000_000, package.OriginalQuantity);
        Assert.Equal(500_000_000, package.RemainingQuantity);
        Assert.Equal(25_000, package.OriginalValue);
        Assert.Equal(25_000, package.RemainingValue);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(500_000_000, balance.Quantity);
        Assert.Equal(25_000, balance.InventoryValue);
    }

    [Fact]
    public async Task PurchaseAsync_ShouldMultiplyPackageCountByConfiguredBreadBagContent()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var unit = await database.Context.IngredientUnits
            .SingleAsync(x => x.Id == database.IngredientUnitId);
        unit.ConversionFactor = 15_000_000;
        await database.Context.SaveChangesAsync();

        var result = await database.Service.PurchaseAsync(new PurchaseStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            [
                new PurchaseStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    PackageCount = 2,
                    TotalValue = 150m
                }
            ]
        });

        Assert.True(result.IsSuccess);

        var packages = await database.Context.StockPackages
            .OrderBy(x => x.Id)
            .ToListAsync();
        Assert.Equal(2, packages.Count);
        Assert.All(packages, package =>
        {
            Assert.Equal(15_000_000, package.OriginalQuantity);
            Assert.Equal(15_000_000, package.RemainingQuantity);
        });

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(30_000_000, balance.Quantity);
        Assert.Equal(15_000, balance.InventoryValue);
    }

    [Fact]
    public async Task OpenStockAsync_ShouldConvertPartialPackagingQuantitiesAndValueToBaseUnits()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var unit = await database.Context.IngredientUnits
            .SingleAsync(x => x.Id == database.IngredientUnitId);
        unit.ConversionFactor = 500_000_000;
        await database.Context.SaveChangesAsync();

        var result = await database.Service.OpenStockAsync(new OpenStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            [
                new OpeningStockLineDto
                {
                    IngredientUnitId = database.IngredientUnitId,
                    OriginalQuantity = 1m,
                    RemainingQuantity = 0.5m,
                    TotalValue = 250m
                }
            ]
        });

        Assert.True(result.IsSuccess);

        var package = await database.Context.StockPackages.SingleAsync();
        Assert.Equal(500_000_000, package.OriginalQuantity);
        Assert.Equal(250_000_000, package.RemainingQuantity);
        Assert.Equal(25_000, package.OriginalValue);
        Assert.Equal(12_500, package.RemainingValue);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(250_000_000, balance.Quantity);
        Assert.Equal(12_500, balance.InventoryValue);
    }

    [Fact]
    public async Task PurchaseAsync_ShouldSplitTotalValueAcrossPackagesExactly()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 0,
            unitStockQuantity: 0,
            inventoryValue: 0);

        var ingredientUnit = await database.Context.IngredientUnits
            .SingleAsync(x => x.Id == database.IngredientUnitId);
        ingredientUnit.ConversionFactor = 500_000;
        await database.Context.SaveChangesAsync();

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
    public async Task GetTransactionsAsync_ShouldReturnReadablePackageHistory()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 2_000);

        var packageId = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var consume = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.BaseIngredientUnitId,
            BaseQuantity = 0.25m
        });
        Assert.True(consume.IsSuccess);

        var history = await database.Service.GetTransactionsAsync(database.IngredientId);
        Assert.True(history.IsSuccess);

        var transaction = Assert.Single(
            history.Data!.Where(x => x.Type == InventoryTransactionType.Consumption));
        Assert.Equal(-0.25m, transaction.BaseQuantityDelta);
        Assert.Equal(-5m, transaction.InventoryValueDelta);
        Assert.Equal("kg", transaction.BaseUnitSymbol);
        Assert.Equal(packageId!.Value, Assert.Single(transaction.StockPackageIds));
    }

    [Fact]
    public async Task SetCurrentStockPackageAsync_ShouldChangeSourceWithoutMovingStock()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 2_000_000,
            inventoryValue: 20_000);

        var first = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 10_000,
            remainingValue: 10_000,
            status: PackageStatus.Opened,
            createdAtUtc: DateTime.UtcNow.AddMinutes(-2));

        var second = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 10_000,
            remainingValue: 10_000,
            status: PackageStatus.Opened,
            createdAtUtc: DateTime.UtcNow.AddMinutes(-1));

        var quantityBefore = await database.Context.StockBalances
            .Where(x => x.IngredientId == database.IngredientId)
            .Select(x => x.Quantity)
            .SingleAsync();
        var valueBefore = await database.Context.StockBalances
            .Where(x => x.IngredientId == database.IngredientId)
            .Select(x => x.InventoryValue)
            .SingleAsync();
        var transactionCountBefore =
            await database.Context.InventoryTransactions.CountAsync();

        var result = await database.IngredientService.SetCurrentStockPackageAsync(
            new SetCurrentStockPackageDto
            {
                IngredientId = database.IngredientId,
                StockPackageId = first.Id
            });

        Assert.True(result.IsSuccess);
        Assert.Equal(first.Id, result.Data!.CurrentStockPackageId);
        var otherOpened = Assert.Single(result.Data.OtherOpenedPackages);
        Assert.Equal(second.Id, otherOpened.Id);
        Assert.Equal(database.IngredientUnitId, otherOpened.IngredientUnitId);

        var ingredient = await database.Context.Ingredients
            .SingleAsync(x => x.Id == database.IngredientId);
        Assert.Equal(first.Id, ingredient.CurrentStockPackageId);

        Assert.Equal(quantityBefore, await database.Context.StockBalances
            .Where(x => x.IngredientId == database.IngredientId)
            .Select(x => x.Quantity)
            .SingleAsync());
        Assert.Equal(valueBefore, await database.Context.StockBalances
            .Where(x => x.IngredientId == database.IngredientId)
            .Select(x => x.InventoryValue)
            .SingleAsync());
        Assert.Equal(transactionCountBefore,
            await database.Context.InventoryTransactions.CountAsync());
    }

    [Fact]
    public async Task PurchaseReturnAsync_ShouldRejectCurrentStockSource()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 2_000);

        var packageId = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var result = await database.Service.PurchaseReturnAsync(new PurchaseReturnDto
        {
            IngredientId = database.IngredientId,
            StockPackageId = packageId!.Value
        });

        Assert.False(result.IsSuccess);
        Assert.Contains("current stock source", result.Message);
        Assert.Equal(1_000_000, (await database.Context.StockPackages
            .SingleAsync(x => x.Id == packageId)).RemainingQuantity);
        Assert.Empty(await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.PurchaseReturn)
            .ToListAsync());
    }

    [Fact]
    public async Task PurchaseReturnAsync_ShouldRejectNegativePackageBalance()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: -1_000_000,
            unitStockQuantity: -1_000_000,
            inventoryValue: 0);

        var packageId = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var ingredient = await database.Context.Ingredients
            .SingleAsync(x => x.Id == database.IngredientId);
        ingredient.CurrentStockPackageId = null;
        await database.Context.SaveChangesAsync();

        var result = await database.Service.PurchaseReturnAsync(new PurchaseReturnDto
        {
            IngredientId = database.IngredientId,
            StockPackageId = packageId!.Value
        });

        Assert.False(result.IsSuccess);
        Assert.Empty(await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.PurchaseReturn)
            .ToListAsync());
    }

    [Fact]
    public async Task PurchaseReturnAsync_ShouldReturnEntireRemainingPackageAndUpdateBothBalances()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 10_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 600_000,
            originalValue: 10_000,
            remainingValue: 6_000,
            status: PackageStatus.Opened,
            createdAtUtc: DateTime.UtcNow);

        await database.AddPackageAsync(
            originalQuantity: 400_000,
            remainingQuantity: 400_000,
            originalValue: 4_000,
            remainingValue: 4_000,
            status: PackageStatus.Unopened,
            createdAtUtc: DateTime.UtcNow.AddMinutes(-1));

        var result = await database.Service.PurchaseReturnAsync(
            new PurchaseReturnDto
            {
                IngredientId = database.IngredientId,
                StockPackageId = package.Id,
                Notes = "Returned to supplier"
            });

        Assert.True(result.IsSuccess);
        await AssertInvariantsAsync(database);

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
        Assert.Equal(4_000, aggregateBalance.InventoryValue);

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
            inventoryValue: 0);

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
        public IngredientService IngredientService { get; }

        public int IngredientId { get; private set; }
        public int IngredientUnitId { get; private set; }
        public int BaseIngredientUnitId { get; private set; }
        public int SecondaryPackagingIngredientUnitId { get; private set; }
        private long _seedPackageId;

        private TestDatabase(
            SqliteConnection connection,
            ApplicationDbContext context)
        {
            _connection = connection;
            Context = context;
            var unitOfWork = new UnitOfWork(context);
            Service = new InventoryService(unitOfWork);
            IngredientService = new IngredientService(unitOfWork);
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

            var secondaryPackagingUnit = new Unit
            {
                Name = "Test Box",
                Symbol = "tbx",
                Dimension = null,
                IsSystem = false
            };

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
                IsPackaging = false,
                ConversionFactor = InventoryPrecision.QuantityScale,
                StockBalance = new IngredientStockBalance
                {
                    Quantity = stockQuantity - unitStockQuantity,
                    UnassignedQuantity = stockQuantity - unitStockQuantity,
                    InventoryValue = 0,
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
                    InventoryValue = inventoryValue,
                    UpdatedAtUtc = now
                }
            };

            var secondaryPackagingIngredientUnit = new IngredientUnit
            {
                Ingredient = ingredient,
                Unit = secondaryPackagingUnit,
                IsPackaging = true,
                ConversionFactor = InventoryPrecision.QuantityScale,
                StockBalance = new IngredientStockBalance
                {
                    Quantity = 0,
                    UnassignedQuantity = 0,
                    InventoryValue = 0,
                    UpdatedAtUtc = now
                }
            };

            ingredient.Units.Add(baseIngredientUnit);
            ingredient.Units.Add(selectedIngredientUnit);
            ingredient.Units.Add(secondaryPackagingIngredientUnit);

            context.Ingredients.Add(ingredient);

            await context.SaveChangesAsync();

            long seedPackageId = 0;

            if (unitStockQuantity != 0)
            {
                var seedTransaction = new InventoryTransaction
                {
                    IngredientId = ingredient.Id,
                    IngredientUnitId = selectedIngredientUnit.Id,
                    Type = InventoryTransactionType.BalanceReset,
                    QuantityDelta = unitStockQuantity,
                    InventoryValueDelta = inventoryValue,
                    CreatedAtUtc = now
                };

                var seedPackage = new StockPackage
                {
                    IngredientUnit = selectedIngredientUnit,
                    CreatedFromTransaction = seedTransaction,
                    OriginalQuantity = Math.Max(1L, unitStockQuantity),
                    RemainingQuantity = unitStockQuantity,
                    OriginalValue = inventoryValue,
                    RemainingValue = inventoryValue,
                    Status = unitStockQuantity == 0
                        ? PackageStatus.Empty
                        : PackageStatus.Opened,
                    CreatedAtUtc = now
                };

                context.InventoryTransactions.Add(seedTransaction);
                context.StockPackages.Add(seedPackage);
                await context.SaveChangesAsync();

                ingredient.CurrentStockPackageId = seedPackage.Id;
                seedPackageId = seedPackage.Id;
                await context.SaveChangesAsync();
            }

            return new TestDatabase(connection, context)
            {
                IngredientId = ingredient.Id,
                IngredientUnitId = selectedIngredientUnit.Id,
                BaseIngredientUnitId = baseIngredientUnit.Id,
                SecondaryPackagingIngredientUnitId =
                    secondaryPackagingIngredientUnit.Id,
                _seedPackageId = seedPackageId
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

            if (_seedPackageId != 0)
            {
                var ingredient = await Context.Ingredients
                    .SingleAsync(x => x.Id == IngredientId);
                ingredient.CurrentStockPackageId = null;

                var seedPackage = await Context.StockPackages
                    .SingleAsync(x => x.Id == _seedPackageId);
                Context.StockPackages.Remove(seedPackage);
                _seedPackageId = 0;
            }

            Context.Add(package);
            await Context.SaveChangesAsync();

            var owner = await Context.Ingredients
                .SingleAsync(x => x.Id == IngredientId);
            owner.CurrentStockPackageId = package.Id;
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
