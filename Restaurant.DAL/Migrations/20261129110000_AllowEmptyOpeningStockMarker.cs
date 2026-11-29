using Microsoft.EntityFrameworkCore.Migrations;

namespace Restaurant.DAL.Migrations;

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
