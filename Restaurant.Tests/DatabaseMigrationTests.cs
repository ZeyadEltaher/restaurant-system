using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Restaurant.DAL.Context;

namespace Restaurant.Tests;

public class DatabaseMigrationTests
{
    [Fact]
    public async Task Migrations_ShouldCreateTheDesktopDatabaseAndSeedSystemUnits()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var context = new ApplicationDbContext(options);
        await context.Database.MigrateAsync();

        var migrations = await context.Database.GetAppliedMigrationsAsync();
        Assert.NotEmpty(migrations);

        var units = await context.Units
            .AsNoTracking()
            .ToListAsync();
        Assert.NotEmpty(units);
        Assert.Contains(units, unit => unit.IsSystem);

        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA table_info('Ingredients');";

        await using var reader = await command.ExecuteReaderAsync();
        var columns = new List<string>();
        while (await reader.ReadAsync())
            columns.Add(reader.GetString(1));

        Assert.Contains("CurrentStockPackageId", columns);

        foreach (var table in new[] { "MenuItems", "Recipes", "RecipeIngredients", "Orders", "OrderLines" })
        {
            await using var tableCommand = connection.CreateCommand();
            tableCommand.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=$name;";
            tableCommand.Parameters.AddWithValue("$name", table);
            Assert.Equal(1L, await tableCommand.ExecuteScalarAsync());
        }

        await using var menuImageCommand = connection.CreateCommand();
        menuImageCommand.CommandText = "PRAGMA table_info('MenuItems');";
        await using var menuImageReader = await menuImageCommand.ExecuteReaderAsync();
        var menuColumns = new List<string>();
        while (await menuImageReader.ReadAsync()) menuColumns.Add(menuImageReader.GetString(1));
        Assert.Contains("ImagePath", menuColumns);

        await using var orderTraceCommand = connection.CreateCommand();
        orderTraceCommand.CommandText = "PRAGMA table_info('InventoryTransactions');";
        await using var orderTraceReader = await orderTraceCommand.ExecuteReaderAsync();
        var transactionColumns = new List<string>();
        while (await orderTraceReader.ReadAsync()) transactionColumns.Add(orderTraceReader.GetString(1));
        Assert.Contains("OrderLineId", transactionColumns);

        await using var foreignKeyCommand = connection.CreateCommand();
        foreignKeyCommand.CommandText = "PRAGMA foreign_key_check;";
        await using var foreignKeyReader = await foreignKeyCommand.ExecuteReaderAsync();
        Assert.False(await foreignKeyReader.ReadAsync());
    }
}
