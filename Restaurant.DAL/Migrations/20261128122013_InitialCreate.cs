using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Restaurant.DAL.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Units",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Symbol = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    Dimension = table.Column<int>(type: "INTEGER", nullable: true),
                    IsSystem = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Units", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ingredients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    BaseUnitId = table.Column<int>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ingredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ingredients_Units_BaseUnitId",
                        column: x => x.BaseUnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IngredientUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IngredientId = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitId = table.Column<int>(type: "INTEGER", nullable: false),
                    ConversionFactor = table.Column<long>(type: "INTEGER", nullable: false),
                    IsPackaging = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientUnits", x => x.Id);
                    table.UniqueConstraint("AK_IngredientUnits_IngredientId_Id", x => new { x.IngredientId, x.Id });
                    table.CheckConstraint("CK_IngredientUnits_ConversionFactor", "\"ConversionFactor\" > 0");
                    table.ForeignKey(
                        name: "FK_IngredientUnits_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IngredientUnits_Units_UnitId",
                        column: x => x.UnitId,
                        principalTable: "Units",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockBalances",
                columns: table => new
                {
                    IngredientId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<long>(type: "INTEGER", nullable: false),
                    InventoryValue = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockBalances", x => x.IngredientId);
                    table.ForeignKey(
                        name: "FK_StockBalances_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IngredientStockBalances",
                columns: table => new
                {
                    IngredientUnitId = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<long>(type: "INTEGER", nullable: false),
                    UnassignedQuantity = table.Column<long>(type: "INTEGER", nullable: false),
                    InventoryValue = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientStockBalances", x => x.IngredientUnitId);
                    table.ForeignKey(
                        name: "FK_IngredientStockBalances_IngredientUnits_IngredientUnitId",
                        column: x => x.IngredientUnitId,
                        principalTable: "IngredientUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IngredientId = table.Column<int>(type: "INTEGER", nullable: false),
                    IngredientUnitId = table.Column<int>(type: "INTEGER", nullable: true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    UnitQuantityDelta = table.Column<long>(type: "INTEGER", nullable: true),
                    QuantityDelta = table.Column<long>(type: "INTEGER", nullable: false),
                    ConversionFactorSnapshot = table.Column<long>(type: "INTEGER", nullable: true),
                    InventoryValueDelta = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTransactions", x => x.Id);
                    table.CheckConstraint("CK_InventoryTransactions_NonZeroChange", "\"QuantityDelta\" <> 0 OR COALESCE(\"UnitQuantityDelta\", 0) <> 0 OR \"InventoryValueDelta\" <> 0");
                    table.CheckConstraint("CK_InventoryTransactions_UnitSnapshot", "(\"IngredientUnitId\" IS NULL AND \"UnitQuantityDelta\" IS NULL AND \"ConversionFactorSnapshot\" IS NULL) OR (\"IngredientUnitId\" IS NOT NULL AND ((\"UnitQuantityDelta\" IS NOT NULL AND \"ConversionFactorSnapshot\" > 0) OR (\"UnitQuantityDelta\" IS NULL AND \"ConversionFactorSnapshot\" IS NULL)))");
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_IngredientUnits_IngredientId_IngredientUnitId",
                        columns: x => new { x.IngredientId, x.IngredientUnitId },
                        principalTable: "IngredientUnits",
                        principalColumns: new[] { "IngredientId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryTransactions_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockPackages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    IngredientUnitId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedFromTransactionId = table.Column<long>(type: "INTEGER", nullable: false),
                    OriginalQuantity = table.Column<long>(type: "INTEGER", nullable: false),
                    RemainingQuantity = table.Column<long>(type: "INTEGER", nullable: false),
                    OriginalValue = table.Column<long>(type: "INTEGER", nullable: false),
                    RemainingValue = table.Column<long>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockPackages", x => x.Id);
                    table.CheckConstraint("CK_StockPackages_OriginalQuantity", "\"OriginalQuantity\" > 0");
                    table.CheckConstraint("CK_StockPackages_RemainingQuantity", "\"RemainingQuantity\" >= 0 AND \"RemainingQuantity\" <= \"OriginalQuantity\"");
                    table.CheckConstraint("CK_StockPackages_Values", "\"OriginalValue\" >= 0 AND \"RemainingValue\" >= 0 AND \"RemainingValue\" <= \"OriginalValue\"");
                    table.ForeignKey(
                        name: "FK_StockPackages_IngredientUnits_IngredientUnitId",
                        column: x => x.IngredientUnitId,
                        principalTable: "IngredientUnits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StockPackages_InventoryTransactions_CreatedFromTransactionId",
                        column: x => x.CreatedFromTransactionId,
                        principalTable: "InventoryTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryTransactionPackages",
                columns: table => new
                {
                    InventoryTransactionId = table.Column<long>(type: "INTEGER", nullable: false),
                    StockPackageId = table.Column<long>(type: "INTEGER", nullable: false),
                    QuantityDelta = table.Column<long>(type: "INTEGER", nullable: false),
                    InventoryValueDelta = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryTransactionPackages", x => new { x.InventoryTransactionId, x.StockPackageId });
                    table.CheckConstraint("CK_InventoryTransactionPackages_NonZeroMovement", "\"QuantityDelta\" <> 0 OR \"InventoryValueDelta\" <> 0");
                    table.ForeignKey(
                        name: "FK_InventoryTransactionPackages_InventoryTransactions_InventoryTransactionId",
                        column: x => x.InventoryTransactionId,
                        principalTable: "InventoryTransactions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryTransactionPackages_StockPackages_StockPackageId",
                        column: x => x.StockPackageId,
                        principalTable: "StockPackages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Units",
                columns: new[] { "Id", "Dimension", "IsSystem", "Name", "Symbol" },
                values: new object[,]
                {
                    { 1, 1, true, "Gram", "g" },
                    { 2, 1, true, "Kilogram", "kg" },
                    { 3, 2, true, "Milliliter", "ml" },
                    { 4, 2, true, "Liter", "l" },
                    { 5, 3, true, "Piece", "pc" },
                    { 6, 1, true, "Milligram", "mg" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_BaseUnitId",
                table: "Ingredients",
                column: "BaseUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_Name",
                table: "Ingredients",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IngredientUnits_IngredientId_UnitId",
                table: "IngredientUnits",
                columns: new[] { "IngredientId", "UnitId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IngredientUnits_UnitId",
                table: "IngredientUnits",
                column: "UnitId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactionPackages_StockPackageId",
                table: "InventoryTransactionPackages",
                column: "StockPackageId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_IngredientId_CreatedAtUtc",
                table: "InventoryTransactions",
                columns: new[] { "IngredientId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_IngredientId_IngredientUnitId",
                table: "InventoryTransactions",
                columns: new[] { "IngredientId", "IngredientUnitId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryTransactions_Type",
                table: "InventoryTransactions",
                column: "Type");

            migrationBuilder.CreateIndex(
                name: "IX_StockPackages_CreatedFromTransactionId",
                table: "StockPackages",
                column: "CreatedFromTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_StockPackages_IngredientUnitId_Status_CreatedAtUtc",
                table: "StockPackages",
                columns: new[] { "IngredientUnitId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Units_Name",
                table: "Units",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Units_Symbol",
                table: "Units",
                column: "Symbol",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IngredientStockBalances");

            migrationBuilder.DropTable(
                name: "InventoryTransactionPackages");

            migrationBuilder.DropTable(
                name: "StockBalances");

            migrationBuilder.DropTable(
                name: "StockPackages");

            migrationBuilder.DropTable(
                name: "InventoryTransactions");

            migrationBuilder.DropTable(
                name: "IngredientUnits");

            migrationBuilder.DropTable(
                name: "Ingredients");

            migrationBuilder.DropTable(
                name: "Units");
        }
    }
}
