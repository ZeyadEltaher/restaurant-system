using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.DAL.Entities;

namespace Restaurant.Tests;

public partial class InventoryServiceTests
{
    private static async Task AssertInvariantsAsync(TestDatabase database)
    {
        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.Packages)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(
            ingredient.Units.Sum(x => x.StockBalance!.Quantity),
            ingredient.StockBalance!.Quantity);

        Assert.Equal(
            ingredient.Units.Sum(x => x.StockBalance!.InventoryValue),
            ingredient.StockBalance.InventoryValue);

        foreach (var unit in ingredient.Units)
        {
            Assert.Equal(
                unit.Packages.Sum(p => p.RemainingQuantity)
                    + unit.StockBalance!.UnassignedQuantity,
                unit.StockBalance.Quantity);

            if (unit.IsPackaging)
            {
                Assert.Equal(
                    unit.Packages.Sum(p => p.RemainingValue),
                    unit.StockBalance.InventoryValue);

                Assert.All(
                    unit.Packages.Where(p => p.RemainingQuantity <= 0),
                    p => Assert.Equal(0, p.RemainingValue));
            }
        }
    }

    [Fact]
    public async Task ConsumeAsync_ShouldKeepRepeatedShortagesOnTheSamePackageAtZeroCost()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 5_000_000,
            unitStockQuantity: 5_000_000,
            inventoryValue: 10_000);

        var first = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.IngredientUnitId,
            BaseQuantity = 7m
        });

        Assert.True(first.IsSuccess);
        await AssertInvariantsAsync(database);

        var package = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var firstPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == package);
        Assert.Equal(-2_000_000, firstPackage.RemainingQuantity);
        Assert.Equal(0, firstPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, firstPackage.Status);

        var second = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.IngredientUnitId,
            BaseQuantity = 3m
        });

        Assert.True(second.IsSuccess);
        await AssertInvariantsAsync(database);

        var finalPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == package);
        Assert.Equal(-5_000_000, finalPackage.RemainingQuantity);
        Assert.Equal(0, finalPackage.RemainingValue);
        Assert.Equal(PackageStatus.Opened, finalPackage.Status);

        var transactions = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .Where(x => x.Type == InventoryTransactionType.Consumption)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(2, transactions.Count);
        Assert.Equal(-10_000, transactions[0].InventoryValueDelta);
        Assert.Equal(0, transactions[1].InventoryValueDelta);

        foreach (var transaction in transactions)
        {
            var movement = Assert.Single(transaction.PackageMovements);
            Assert.Equal(package, movement.StockPackageId);
        }

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(-5_000_000, balance.Quantity);
        Assert.Equal(0, balance.InventoryValue);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldPreservePackageValueAcrossRepeatedPartialConsumptions()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 3_000_000,
            unitStockQuantity: 3_000_000,
            inventoryValue: 10_000);

        var packageId = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var expectedValues = new long[] { 3_333, 3_334, 3_333 };
        var actualValues = new List<long>();

        foreach (var expectedValue in expectedValues)
        {
            var result = await database.Service.ConsumeAsync(new ConsumeIngredientDto
            {
                IngredientId = database.IngredientId,
                IngredientUnitId = database.IngredientUnitId,
                BaseQuantity = 1m
            });

            Assert.True(result.IsSuccess);

            var transaction = await database.Context.InventoryTransactions
                .Where(x => x.Type == InventoryTransactionType.Consumption)
                .OrderByDescending(x => x.Id)
                .FirstAsync();

            actualValues.Add(-transaction.InventoryValueDelta);
            Assert.Equal(expectedValue, -transaction.InventoryValueDelta);
            await AssertInvariantsAsync(database);

            var currentPackage = await database.Context.StockPackages
                .SingleAsync(x => x.Id == packageId);
            Assert.Equal(10_000 - actualValues.Sum(), currentPackage.RemainingValue);
        }

        Assert.Equal(expectedValues, actualValues);
        Assert.Equal(10_000, actualValues.Sum());

        var finalPackage = await database.Context.StockPackages
            .SingleAsync(x => x.Id == packageId);
        Assert.Equal(0, finalPackage.RemainingQuantity);
        Assert.Equal(0, finalPackage.RemainingValue);
        Assert.Equal(PackageStatus.Empty, finalPackage.Status);
    }

    [Fact]
    public async Task AdjustmentInAsync_ShouldRecoverNegativePackageAndAddManualValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 5_000);

        var packageId = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var adjustmentOut = await database.Service.AdjustmentOutAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.BaseIngredientUnitId,
                    Quantity = 3m
                }
            }
        });
        Assert.True(adjustmentOut.IsSuccess);

        var adjustmentIn = await database.Service.AdjustmentInAsync(new AdjustStockDto
        {
            IngredientId = database.IngredientId,
            Lines =
            {
                new AdjustmentStockLineDto
                {
                    IngredientUnitId = database.BaseIngredientUnitId,
                    Quantity = 5m,
                    ManualValue = 12.50m
                }
            }
        });
        Assert.True(adjustmentIn.IsSuccess);
        await AssertInvariantsAsync(database);

        var package = await database.Context.StockPackages
            .SingleAsync(x => x.Id == packageId);
        Assert.Equal(3_000_000, package.RemainingQuantity);
        Assert.Equal(1_250, package.RemainingValue);
        Assert.Equal(PackageStatus.Opened, package.Status);
        Assert.Equal(1_000_000, package.OriginalQuantity);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);
        Assert.Equal(3_000_000, balance.Quantity);
        Assert.Equal(1_250, balance.InventoryValue);
    }

    [Fact]
    public async Task WasteAsync_ShouldUseCurrentPackageAndKeepNegativeBalanceThere()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 1_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 2_000);

        var packageId = await database.Context.Ingredients
            .Where(x => x.Id == database.IngredientId)
            .Select(x => x.CurrentStockPackageId)
            .SingleAsync();

        var result = await database.Service.WasteAsync(new WasteIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.IngredientUnitId,
            BaseQuantity = 2m,
            Notes = "Kitchen waste"
        });

        Assert.True(result.IsSuccess);
        await AssertInvariantsAsync(database);

        var package = await database.Context.StockPackages
            .SingleAsync(x => x.Id == packageId);
        Assert.Equal(-1_000_000, package.RemainingQuantity);
        Assert.Equal(0, package.RemainingValue);
        Assert.Equal(PackageStatus.Opened, package.Status);

        var transaction = await database.Context.InventoryTransactions
            .Include(x => x.PackageMovements)
            .SingleAsync(x => x.Type == InventoryTransactionType.Waste);
        Assert.Equal(-2_000_000, transaction.QuantityDelta);
        Assert.Equal(-2_000, transaction.InventoryValueDelta);
        Assert.Equal("Kitchen waste", transaction.Notes);
        var movement = Assert.Single(transaction.PackageMovements);
        Assert.Equal(packageId, movement.StockPackageId);
        Assert.Equal(-2_000_000, movement.QuantityDelta);
        Assert.Equal(-2_000, movement.InventoryValueDelta);
    }
}
