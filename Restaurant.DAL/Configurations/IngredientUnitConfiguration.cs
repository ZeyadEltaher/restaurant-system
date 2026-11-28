using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class IngredientUnitConfiguration
    : IEntityTypeConfiguration<IngredientUnit>
{
    public void Configure(EntityTypeBuilder<IngredientUnit> builder)
    {
        builder.ToTable("IngredientUnits", table =>
        {
            table.HasCheckConstraint(
                "CK_IngredientUnits_ConversionFactor",
                "\"ConversionFactor\" > 0");
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ConversionFactor)
            .IsRequired();

        builder.Property(x => x.IsPackaging)
            .IsRequired();

        builder.HasOne(x => x.Ingredient)
            .WithMany(x => x.Units)
            .HasForeignKey(x => x.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Unit)
            .WithMany(x => x.IngredientUnits)
            .HasForeignKey(x => x.UnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.Packages)
            .WithOne(x => x.IngredientUnit)
            .HasForeignKey(x => x.IngredientUnitId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.IngredientId, x.UnitId })
            .IsUnique();
    }
}
