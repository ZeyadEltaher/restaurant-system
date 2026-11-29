using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Restaurant.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AllowNegativeAndAdjustedPackageBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPackages_RemainingQuantity",
                table: "StockPackages");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPackages_Values",
                table: "StockPackages");

            migrationBuilder.AddColumn<long>(
                name: "CurrentStockPackageId",
                table: "Ingredients",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPackages_Values",
                table: "StockPackages",
                sql: "\"OriginalValue\" >= 0 AND \"RemainingValue\" >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_CurrentStockPackageId",
                table: "Ingredients",
                column: "CurrentStockPackageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Ingredients_StockPackages_CurrentStockPackageId",
                table: "Ingredients",
                column: "CurrentStockPackageId",
                principalTable: "StockPackages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Ingredients_StockPackages_CurrentStockPackageId",
                table: "Ingredients");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StockPackages_Values",
                table: "StockPackages");

            migrationBuilder.DropIndex(
                name: "IX_Ingredients_CurrentStockPackageId",
                table: "Ingredients");

            migrationBuilder.DropColumn(
                name: "CurrentStockPackageId",
                table: "Ingredients");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPackages_RemainingQuantity",
                table: "StockPackages",
                sql: "\"RemainingQuantity\" >= 0 AND \"RemainingQuantity\" <= \"OriginalQuantity\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StockPackages_Values",
                table: "StockPackages",
                sql: "\"OriginalValue\" >= 0 AND \"RemainingValue\" >= 0 AND \"RemainingValue\" <= \"OriginalValue\"");
        }
    }
}
