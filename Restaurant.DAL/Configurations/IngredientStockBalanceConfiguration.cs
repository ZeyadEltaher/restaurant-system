using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class IngredientStockBalanceConfiguration
    : IEntityTypeConfiguration<IngredientStockBalance>
{
    public void Configure(EntityTypeBuilder<IngredientStockBalance> builder)
    {
        builder.ToTable("IngredientStockBalances");

        builder.HasKey(x => x.IngredientUnitId);

        builder.Property(x => x.Quantity)
            .IsRequired();

        builder.Property(x => x.UnassignedQuantity)
            .IsRequired();

        builder.Property(x => x.InventoryValue)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.IngredientUnit)
            .WithOne(x => x.StockBalance)
            .HasForeignKey<IngredientStockBalance>(x => x.IngredientUnitId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
