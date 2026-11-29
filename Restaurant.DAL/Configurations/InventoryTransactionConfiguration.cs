using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class InventoryTransactionConfiguration
    : IEntityTypeConfiguration<InventoryTransaction>
{
    public void Configure(EntityTypeBuilder<InventoryTransaction> builder)
    {
        builder.ToTable("InventoryTransactions", table =>
        {
            table.HasCheckConstraint(
                "CK_InventoryTransactions_NonZeroChange",
                "\"QuantityDelta\" <> 0 OR " +
                "COALESCE(\"UnitQuantityDelta\", 0) <> 0 OR " +
                "\"InventoryValueDelta\" <> 0");

            table.HasCheckConstraint(
                "CK_InventoryTransactions_UnitSnapshot",
                "(\"IngredientUnitId\" IS NULL AND " +
                "\"UnitQuantityDelta\" IS NULL AND " +
                "\"ConversionFactorSnapshot\" IS NULL) OR " +
                "(\"IngredientUnitId\" IS NOT NULL AND " +
                "((\"UnitQuantityDelta\" IS NOT NULL AND " +
                "\"ConversionFactorSnapshot\" > 0) OR " +
                "(\"UnitQuantityDelta\" IS NULL AND " +
                "\"ConversionFactorSnapshot\" IS NULL)))");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Type).IsRequired();
        builder.HasIndex(x => new { x.OrderLineId, x.IngredientId }).IsUnique();
        builder.Property(x => x.QuantityDelta).IsRequired();
        builder.Property(x => x.InventoryValueDelta).IsRequired();
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasOne(x => x.Ingredient)
            .WithMany(x => x.Transactions)
            .HasForeignKey(x => x.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.IngredientUnit)
            .WithMany()
            .HasForeignKey(x => new { x.IngredientId, x.IngredientUnitId })
            .HasPrincipalKey(x => new { x.IngredientId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<RestaurantOrderLine>().WithMany().HasForeignKey(x => x.OrderLineId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.IngredientId, x.CreatedAtUtc });
        builder.HasIndex(x => x.Type);
    }
}