using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public sealed class RestaurantOrderConfiguration : IEntityTypeConfiguration<RestaurantOrder>
{
    public void Configure(EntityTypeBuilder<RestaurantOrder> b)
    {
        b.ToTable("Orders", t => {
            t.HasCheckConstraint("CK_Orders_Totals", "\"SubtotalMinorUnits\" >= 0 AND \"TotalMinorUnits\" >= 0 AND \"TotalMinorUnits\" = \"SubtotalMinorUnits\"");
            t.HasCheckConstraint("CK_Orders_Status", "\"Status\" BETWEEN 1 AND 6");
            t.HasCheckConstraint("CK_Orders_Type", "\"Type\" IN (1,2)");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.OrderNumber).HasMaxLength(40).IsRequired();
        b.HasIndex(x => x.OrderNumber).IsUnique();
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasMany(x => x.Lines).WithOne(x => x.Order).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.Status, x.CreatedAtUtc });
    }
}

public sealed class RestaurantOrderLineConfiguration : IEntityTypeConfiguration<RestaurantOrderLine>
{
    public void Configure(EntityTypeBuilder<RestaurantOrderLine> b)
    {
        b.ToTable("OrderLines", t => {
            t.HasCheckConstraint("CK_OrderLines_Quantity", "\"Quantity\" > 0");
            t.HasCheckConstraint("CK_OrderLines_Prices", "\"UnitPriceMinorUnitsSnapshot\" >= 0 AND \"LineTotalMinorUnits\" >= 0");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.MenuItemNameSnapshot).HasMaxLength(150).IsRequired();
        b.HasOne(x => x.MenuItem).WithMany().HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => x.OrderId);
    }
}