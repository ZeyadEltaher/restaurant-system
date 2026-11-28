using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Configurations;

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.ToTable("Units");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Symbol)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Dimension)
            .IsRequired(false);

        builder.Property(x => x.IsSystem)
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasIndex(x => x.Name).IsUnique();
        builder.HasIndex(x => x.Symbol).IsUnique();

        builder.HasData(
            new Unit { Id = 1, Name = "Gram", Symbol = "g", Dimension = UnitDimension.Mass, IsSystem = true },
            new Unit { Id = 2, Name = "Kilogram", Symbol = "kg", Dimension = UnitDimension.Mass, IsSystem = true },
            new Unit { Id = 3, Name = "Milliliter", Symbol = "ml", Dimension = UnitDimension.Volume, IsSystem = true },
            new Unit { Id = 4, Name = "Liter", Symbol = "l", Dimension = UnitDimension.Volume, IsSystem = true },
            new Unit { Id = 5, Name = "Piece", Symbol = "pc", Dimension = UnitDimension.Count, IsSystem = true },
            new Unit { Id = 6, Name = "Milligram", Symbol = "mg", Dimension = UnitDimension.Mass, IsSystem = true }
        );
    }
}
