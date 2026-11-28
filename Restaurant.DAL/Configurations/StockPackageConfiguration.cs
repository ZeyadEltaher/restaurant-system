using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class StockPackageConfiguration
    : IEntityTypeConfiguration<StockPackage>
{
    public void Configure(EntityTypeBuilder<StockPackage> builder)
    {
        builder.ToTable("StockPackages", table =>
        {
            table.HasCheckConstraint(
                "CK_StockPackages_OriginalQuantity",
                "\"OriginalQuantity\" > 0");

            table.HasCheckConstraint(
                "CK_StockPackages_RemainingQuantity",
                "\"RemainingQuantity\" >= 0 AND " +
                "\"RemainingQuantity\" <= \"OriginalQuantity\"");

            table.HasCheckConstraint(
                "CK_StockPackages_Values",
                "\"OriginalValue\" >= 0 AND " +
                "\"RemainingValue\" >= 0 AND " +
                "\"RemainingValue\" <= \"OriginalValue\"");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.IngredientUnit)
            .WithMany(x => x.Packages)
            .HasForeignKey(x => x.IngredientUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.CreatedFromTransaction)
            .WithMany(x => x.CreatedPackages)
            .HasForeignKey(x => x.CreatedFromTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.IngredientUnitId, x.Status, x.CreatedAtUtc });
        builder.HasIndex(x => x.CreatedFromTransactionId);
    }
}
