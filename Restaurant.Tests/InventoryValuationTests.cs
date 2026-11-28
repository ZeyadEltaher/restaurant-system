using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.DAL.Entities;

namespace Restaurant.Tests;

public partial class InventoryServiceTests
{
    // Invariants that must hold after every inventory operation.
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
                    unit.Packages.Where(p => p.RemainingQuantity == 0),
                    p => Assert.Equal(0, p.RemainingValue));
            }
        }
    }

    [Fact]
    public async Task ConsumeAsync_ShouldRemoveEachPackageOwnCostAndNeverStrandValue()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 2_000_000,
            inventoryValue: 12_000);

        var now = DateTime.UtcNow;

        var expensive = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 10_000,
            remainingValue: 10_000,
            status: PackageStatus.Unopened,
            createdAtUtc: now.AddMinutes(-20));

        var cheap = await database.AddPackageAsync(
            originalQuantity: 1_000_000,
            remainingQuantity: 1_000_000,
            originalValue: 2_000,
            remainingValue: 2_000,
            status: PackageStatus.Unopened,
            createdAtUtc: now.AddMinutes(-10));

        var first = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.IngredientUnitId,
            BaseQuantity = 1m
        });

        Assert.True(first.IsSuccess);
        await AssertInvariantsAsync(database);

        var packages = await database.Context.Set<StockPackage>()
            .ToDictionaryAsync(x => x.Id);

        Assert.Equal(PackageStatus.Empty, packages[expensive.Id].Status);
        Assert.Equal(0, packages[expensive.Id].RemainingValue);
        Assert.Equal(2_000, packages[cheap.Id].RemainingValue);

        var second = await database.Service.ConsumeAsync(new ConsumeIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.IngredientUnitId,
            BaseQuantity = 1m
        });

        Assert.True(second.IsSuccess);
        await AssertInvariantsAsync(database);

        packages = await database.Context.Set<StockPackage>()
            .ToDictionaryAsync(x => x.Id);

        Assert.Equal(0, packages[cheap.Id].RemainingValue);
        Assert.Equal(PackageStatus.Empty, packages[cheap.Id].Status);

        var transactions = await database.Context.InventoryTransactions
            .Where(x => x.Type == InventoryTransactionType.Consumption)
            .OrderBy(x => x.Id)
            .ToListAsync();

        Assert.Equal(-10_000, transactions[0].InventoryValueDelta);
        Assert.Equal(-2_000, transactions[1].InventoryValueDelta);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(0, balance.Quantity);
        Assert.Equal(0, balance.InventoryValue);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldPreservePackageValueAcrossRepeatedPartialConsumptions()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 3_000_000,
            unitStockQuantity: 3_000_000,
            inventoryValue: 10_000);

        var package = await database.AddPackageAsync(
            originalQuantity: 3_000_000,
            remainingQuantity: 3_000_000,
            originalValue: 10_000,
            remainingValue: 10_000,
            status: PackageStatus.Unopened,
            createdAtUtc: DateTime.UtcNow);

        var expectedValues = new long[] { 3_333, 3_334, 3_333 };
        var actualValues = new List<long>();

        foreach (var expectedValue in expectedValues)
        {
            var result = await database.Service.ConsumeAsync(
                new ConsumeIngredientDto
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

            await AssertInvariantsAsync(database);

            var currentPackage = await database.Context.Set<StockPackage>()
                .SingleAsync(x => x.Id == package.Id);

            Assert.Equal(expectedValue,
                expectedValues[actualValues.Count - 1]);

            Assert.Equal(
                10_000 - actualValues.Sum(),
                currentPackage.RemainingValue);
        }

        Assert.Equal(expectedValues, actualValues);
        Assert.Equal(10_000, actualValues.Sum());

        var finalPackage = await database.Context.Set<StockPackage>()
            .SingleAsync(x => x.Id == package.Id);

        Assert.Equal(0, finalPackage.RemainingQuantity);
        Assert.Equal(0, finalPackage.RemainingValue);
        Assert.Equal(PackageStatus.Empty, finalPackage.Status);

        var balance = await database.Context.StockBalances
            .SingleAsync(x => x.IngredientId == database.IngredientId);

        Assert.Equal(0, balance.Quantity);
        Assert.Equal(0, balance.InventoryValue);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldDecreaseQuantitiesButNotValueWhenNoPackagesExist()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 0);

        var result = await database.Service.ConsumeAsync(new ConsumeIngredientDto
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
        Assert.Equal(0, ingredient.StockBalance.InventoryValue);

        Assert.Equal(
            0,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.Consumption, transaction.Type);
        Assert.Equal(-1_000_000, transaction.QuantityDelta);
        Assert.Null(transaction.UnitQuantityDelta);
        Assert.Equal(0, transaction.InventoryValueDelta);
        Assert.Null(transaction.ConversionFactorSnapshot);
        Assert.Equal("Test consumption", transaction.Notes);
    }

    [Fact]
    public async Task ConsumeAsync_ShouldAllowNegativeStock()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 0);

        var result = await database.Service.ConsumeAsync(new ConsumeIngredientDto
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
        Assert.Equal(
            -2_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(-3_000_000, transaction.QuantityDelta);
        Assert.Equal(0, transaction.InventoryValueDelta);
    }

    [Fact]
    public async Task WasteAsync_ShouldAllowNegativeStock()
    {
        await using var database = await TestDatabase.CreateAsync(
            stockQuantity: 2_000_000,
            unitStockQuantity: 1_000_000,
            inventoryValue: 0);

        var result = await database.Service.WasteAsync(new WasteIngredientDto
        {
            IngredientId = database.IngredientId,
            IngredientUnitId = database.IngredientUnitId,
            BaseQuantity = 3m,
            Notes = "Test waste"
        });

        Assert.True(result.IsSuccess);

        var ingredient = await database.Context.Ingredients
            .Include(x => x.StockBalance)
            .Include(x => x.Units)
                .ThenInclude(x => x.StockBalance)
            .SingleAsync(x => x.Id == database.IngredientId);

        Assert.Equal(-1_000_000, ingredient.StockBalance!.Quantity);
        Assert.Equal(
            -2_000_000,
            ingredient.Units.Single(x => x.Id == database.IngredientUnitId)
                .StockBalance!.Quantity);

        var transaction = await database.Context.InventoryTransactions
            .SingleAsync();

        Assert.Equal(InventoryTransactionType.Waste, transaction.Type);
        Assert.Equal(-3_000_000, transaction.QuantityDelta);
        Assert.Equal(0, transaction.InventoryValueDelta);
        Assert.Equal("Test waste", transaction.Notes);
    }
}
