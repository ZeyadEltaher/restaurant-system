using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("RecipeIngredients", table =>
        {
            table.HasCheckConstraint("CK_RecipeIngredients_Quantity", "\"QuantityBaseUnits\" > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.QuantityBaseUnits).IsRequired();
        builder.Property(x => x.PreparationNote).HasMaxLength(500);
        builder.HasOne(x => x.Recipe).WithMany(x => x.Ingredients)
            .HasForeignKey(x => x.RecipeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.IngredientUnit).WithMany()
            .HasForeignKey(x => x.IngredientUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Ingredient).WithMany()
            .HasForeignKey(x => x.IngredientId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.RecipeId, x.IngredientId }).IsUnique();
        builder.HasIndex(x => x.IngredientUnitId);
    }
}