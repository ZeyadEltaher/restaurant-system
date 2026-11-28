using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class InventoryTransactionPackageConfiguration
    : IEntityTypeConfiguration<InventoryTransactionPackage>
{
    public void Configure(EntityTypeBuilder<InventoryTransactionPackage> builder)
    {
        builder.ToTable("InventoryTransactionPackages", table =>
        {
            table.HasCheckConstraint(
                "CK_InventoryTransactionPackages_NonZeroMovement",
                "\"QuantityDelta\" <> 0 OR \"InventoryValueDelta\" <> 0");
        });

        builder.HasKey(x => new
        {
            x.InventoryTransactionId,
            x.StockPackageId
        });

        builder.HasOne(x => x.InventoryTransaction)
            .WithMany(x => x.PackageMovements)
            .HasForeignKey(x => x.InventoryTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.StockPackage)
            .WithMany(x => x.Movements)
            .HasForeignKey(x => x.StockPackageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.StockPackageId);
    }
}
