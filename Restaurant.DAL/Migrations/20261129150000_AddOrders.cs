using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Restaurant.DAL.Context;

namespace Restaurant.DAL.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261129150000_AddOrders")]
public partial class AddOrders : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Orders",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER").Annotation("Sqlite:Autoincrement", true),
                OrderNumber = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                Status = table.Column<int>(type: "INTEGER", nullable: false),
                Type = table.Column<int>(type: "INTEGER", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                SubtotalMinorUnits = table.Column<long>(type: "INTEGER", nullable: false),
                TotalMinorUnits = table.Column<long>(type: "INTEGER", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                InventoryConsumedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Orders", x => x.Id);
                table.CheckConstraint("CK_Orders_Totals", "\"SubtotalMinorUnits\" >= 0 AND \"TotalMinorUnits\" >= 0 AND \"TotalMinorUnits\" = \"SubtotalMinorUnits\"");
                table.CheckConstraint("CK_Orders_Status", "\"Status\" BETWEEN 1 AND 6");
                table.CheckConstraint("CK_Orders_Type", "\"Type\" IN (1,2)");
            });

        migrationBuilder.CreateTable(
            name: "OrderLines",
            columns: table => new
            {
                Id = table.Column<long>(type: "INTEGER").Annotation("Sqlite:Autoincrement", true),
                OrderId = table.Column<long>(type: "INTEGER", nullable: false),
                MenuItemId = table.Column<int>(type: "INTEGER", nullable: false),
                MenuItemNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                UnitPriceMinorUnitsSnapshot = table.Column<long>(type: "INTEGER", nullable: false),
                Quantity = table.Column<int>(type: "INTEGER", nullable: false),
                LineTotalMinorUnits = table.Column<long>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OrderLines", x => x.Id);
                table.CheckConstraint("CK_OrderLines_Quantity", "\"Quantity\" > 0");
                table.CheckConstraint("CK_OrderLines_Prices", "\"UnitPriceMinorUnitsSnapshot\" >= 0 AND \"LineTotalMinorUnits\" >= 0");
                table.ForeignKey("FK_OrderLines_Orders_OrderId", x => x.OrderId, "Orders", "Id", onDelete: ReferentialAction.Cascade);
                table.ForeignKey("FK_OrderLines_MenuItems_MenuItemId", x => x.MenuItemId, "MenuItems", "Id", onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex("IX_Orders_OrderNumber", "Orders", "OrderNumber", unique: true);
        migrationBuilder.CreateIndex("IX_Orders_Status_CreatedAtUtc", "Orders", new[] { "Status", "CreatedAtUtc" });
        migrationBuilder.CreateIndex("IX_OrderLines_OrderId", "OrderLines", "OrderId");
        migrationBuilder.CreateIndex("IX_OrderLines_MenuItemId", "OrderLines", "MenuItemId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("OrderLines");
        migrationBuilder.DropTable("Orders");
    }
}