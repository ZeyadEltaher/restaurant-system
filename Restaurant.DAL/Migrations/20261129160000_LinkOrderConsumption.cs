using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Restaurant.DAL.Context;

namespace Restaurant.DAL.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261129160000_LinkOrderConsumption")]
public partial class LinkOrderConsumption : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "OrderLineId",
            table: "InventoryTransactions",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_InventoryTransactions_OrderLineId_IngredientId",
            table: "InventoryTransactions",
            columns: new[] { "OrderLineId", "IngredientId" },
            unique: true);

    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex("IX_InventoryTransactions_OrderLineId_IngredientId", "InventoryTransactions");
        migrationBuilder.DropColumn("OrderLineId", "InventoryTransactions");
    }
}