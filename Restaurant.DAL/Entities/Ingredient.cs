namespace Restaurant.DAL.Entities;

public class Ingredient
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int BaseUnitId { get; set; }

    // The manually selected package used as the current stock source.
    public long? CurrentStockPackageId { get; set; }

    public StockPackage? CurrentStockPackage { get; set; }

    public bool IsActive { get; set; } = true;

    public bool OpeningStockRecorded { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public Unit BaseUnit { get; set; } = null!;

    public ICollection<IngredientUnit> Units { get; set; }
        = new List<IngredientUnit>();

    public StockBalance? StockBalance { get; set; }

    public ICollection<InventoryTransaction> Transactions { get; set; }
        = new List<InventoryTransaction>();
}
