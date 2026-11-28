namespace Restaurant.DAL.Entities;

public class StockPackage
{
    public long Id { get; set; }
    public int IngredientUnitId { get; set; }

    // The transaction that originally created this physical package.
    public long CreatedFromTransactionId { get; set; }

    // Quantities use the ingredient's base unit and QuantityScale.
    public long OriginalQuantity { get; set; }
    public long RemainingQuantity { get; set; }

    // Values are stored in piastres.
    public long OriginalValue { get; set; }
    public long RemainingValue { get; set; }

    public PackageStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public IngredientUnit IngredientUnit { get; set; } = null!;
    public InventoryTransaction CreatedFromTransaction { get; set; } = null!;

    public ICollection<InventoryTransactionPackage> Movements { get; set; }
        = new List<InventoryTransactionPackage>();
}
