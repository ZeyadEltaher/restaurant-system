using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class StockBalanceConfiguration
    : IEntityTypeConfiguration<StockBalance>
{
    public void Configure(EntityTypeBuilder<StockBalance> builder)
    {
        builder.ToTable("StockBalances");

        builder.HasKey(x => x.IngredientId);

        builder.Property(x => x.Quantity)
            .IsRequired();

        builder.Property(x => x.InventoryValue)
            .IsRequired();

        builder.Property(x => x.UpdatedAtUtc)
            .IsRequired();

        builder.HasOne(x => x.Ingredient)
            .WithOne(x => x.StockBalance)
            .HasForeignKey<StockBalance>(x => x.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
