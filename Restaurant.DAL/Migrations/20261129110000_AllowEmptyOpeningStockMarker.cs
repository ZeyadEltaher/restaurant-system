using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Restaurant.DAL.Context;

namespace Restaurant.DAL.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261129110000_AllowEmptyOpeningStockMarker")]
public partial class AllowEmptyOpeningStockMarker : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_InventoryTransactions_NonZeroChange",
            table: "InventoryTransactions");

        migrationBuilder.AddCheckConstraint(
            name: "CK_InventoryTransactions_NonZeroChange",
            table: "InventoryTransactions",
            sql: "\"Type\" = 1 OR \"QuantityDelta\" <> 0 OR COALESCE(\"UnitQuantityDelta\", 0) <> 0 OR \"InventoryValueDelta\" <> 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_InventoryTransactions_NonZeroChange",
            table: "InventoryTransactions");

        migrationBuilder.AddCheckConstraint(
            name: "CK_InventoryTransactions_NonZeroChange",
            table: "InventoryTransactions",
            sql: "\"QuantityDelta\" <> 0 OR COALESCE(\"UnitQuantityDelta\", 0) <> 0 OR \"InventoryValueDelta\" <> 0");
    }
}
