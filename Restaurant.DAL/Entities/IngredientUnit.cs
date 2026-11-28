namespace Restaurant.DAL.Entities;

public class IngredientUnit
{
    public int Id { get; set; }
    public int IngredientId { get; set; }
    public int UnitId { get; set; }

    // Number of base units represented by one selected unit.
    public long ConversionFactor { get; set; }

    // True only when this ingredient-specific unit represents a physical package.
    public bool IsPackaging { get; set; }

    public Ingredient Ingredient { get; set; } = null!;
    public Unit Unit { get; set; } = null!;
    public IngredientStockBalance? StockBalance { get; set; }

    public ICollection<StockPackage> Packages { get; set; }
        = new List<StockPackage>();
}
