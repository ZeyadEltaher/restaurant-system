using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipes", table =>
        {
            table.HasCheckConstraint("CK_Recipes_Yield", "\"YieldServings\" > 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.YieldServings).IsRequired();
        builder.Property(x => x.Instructions).HasMaxLength(4000);
        builder.Property(x => x.UpdatedAtUtc).IsRequired();
        builder.HasIndex(x => x.MenuItemId).IsUnique();
        builder.HasOne(x => x.MenuItem).WithMany()
            .HasForeignKey(x => x.MenuItemId).OnDelete(DeleteBehavior.Restrict);
    }
}