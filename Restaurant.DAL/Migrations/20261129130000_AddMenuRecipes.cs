using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Restaurant.DAL.Context;

namespace Restaurant.DAL.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261129130000_AddMenuRecipes")]
public partial class AddMenuRecipes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MenuItems",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER").Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                PriceMinorUnits = table.Column<long>(type: "INTEGER", nullable: false),
                IsActive = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MenuItems", x => x.Id);
                table.CheckConstraint("CK_MenuItems_Price", "\"PriceMinorUnits\" >= 0");
            });

        migrationBuilder.CreateTable(
            name: "Recipes",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER").Annotation("Sqlite:Autoincrement", true),
                MenuItemId = table.Column<int>(type: "INTEGER", nullable: false),
                YieldServings = table.Column<int>(type: "INTEGER", nullable: false),
                Instructions = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Recipes", x => x.Id);
                table.CheckConstraint("CK_Recipes_Yield", "\"YieldServings\" > 0");
                table.ForeignKey("FK_Recipes_MenuItems_MenuItemId", x => x.MenuItemId, "MenuItems", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RecipeIngredients",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER").Annotation("Sqlite:Autoincrement", true),
                RecipeId = table.Column<int>(type: "INTEGER", nullable: false),
                IngredientId = table.Column<int>(type: "INTEGER", nullable: false),
                IngredientUnitId = table.Column<int>(type: "INTEGER", nullable: false),
                UnitQuantityScaled = table.Column<long>(type: "INTEGER", nullable: false),
                ConversionFactorSnapshot = table.Column<long>(type: "INTEGER", nullable: false),
                QuantityBaseUnits = table.Column<long>(type: "INTEGER", nullable: false),
                IsOptional = table.Column<bool>(type: "INTEGER", nullable: false),
                PreparationNote = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RecipeIngredients", x => x.Id);
                table.CheckConstraint("CK_RecipeIngredients_Quantity", "\"QuantityBaseUnits\" > 0");
                table.ForeignKey("FK_RecipeIngredients_Recipes_RecipeId", x => x.RecipeId, "Recipes", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_RecipeIngredients_Ingredients_IngredientId", x => x.IngredientId, "Ingredients", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_RecipeIngredients_IngredientUnits_IngredientUnitId", x => x.IngredientUnitId, "IngredientUnits", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_MenuItems_Name", "MenuItems", "Name", unique: true);
        migrationBuilder.CreateIndex("IX_Recipes_MenuItemId", "Recipes", "MenuItemId", unique: true);
        migrationBuilder.CreateIndex("IX_RecipeIngredients_IngredientId", "RecipeIngredients", "IngredientId");
        migrationBuilder.CreateIndex("IX_RecipeIngredients_IngredientUnitId", "RecipeIngredients", "IngredientUnitId");
        migrationBuilder.CreateIndex("IX_RecipeIngredients_RecipeId_IngredientId", "RecipeIngredients", new[] { "RecipeId", "IngredientId" }, unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("RecipeIngredients");
        migrationBuilder.DropTable("Recipes");
        migrationBuilder.DropTable("MenuItems");
    }
}
