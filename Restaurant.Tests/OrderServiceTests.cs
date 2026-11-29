using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Implementations;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;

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
        var service = new OrderService(db);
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
}