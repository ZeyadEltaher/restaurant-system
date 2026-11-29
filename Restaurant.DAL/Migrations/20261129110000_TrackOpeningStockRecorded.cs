using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Restaurant.DAL.Context;

namespace Restaurant.DAL.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261129110000_TrackOpeningStockRecorded")]
public partial class TrackOpeningStockRecorded : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "OpeningStockRecorded",
            table: "Ingredients",
            type: "INTEGER",
            nullable: false,
            defaultValue: false);

        migrationBuilder.Sql(
            "UPDATE Ingredients SET OpeningStockRecorded = 1 " +
            "WHERE EXISTS (SELECT 1 FROM InventoryTransactions " +
            "WHERE InventoryTransactions.IngredientId = Ingredients.Id " +
            "AND InventoryTransactions.Type = 1);");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "OpeningStockRecorded",
            table: "Ingredients");
    }
}
