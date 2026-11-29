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

        migrationBuilder.AddForeignKey(
            name: "FK_InventoryTransactions_OrderLines_OrderLineId",
            table: "InventoryTransactions",
            column: "OrderLineId",
            principalTable: "OrderLines",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_InventoryTransactions_OrderLines_OrderLineId", "InventoryTransactions");
        migrationBuilder.DropIndex("IX_InventoryTransactions_OrderLineId_IngredientId", "InventoryTransactions");
        migrationBuilder.DropColumn("OrderLineId", "InventoryTransactions");
    }
}