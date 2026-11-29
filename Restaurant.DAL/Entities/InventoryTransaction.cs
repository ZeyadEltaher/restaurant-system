namespace Restaurant.DAL.Entities;

public class InventoryTransaction
{
    public long Id { get; set; }
    public int IngredientId { get; set; }

    // Null only for ingredient-wide operations such as BalanceReset.
    public int? IngredientUnitId { get; set; }
    public long? OrderLineId { get; set; }

    public InventoryTransactionType Type { get; set; }

    // Signed quantity change in the selected ingredient unit.
    public long? UnitQuantityDelta { get; set; }

    // Signed quantity change in the ingredient's base unit.
    public long QuantityDelta { get; set; }

    // Conversion factor used when this transaction was created.
    public long? ConversionFactorSnapshot { get; set; }

    // Signed inventory value change in piastres.
    public long InventoryValueDelta { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public string? Notes { get; set; }

    public Ingredient Ingredient { get; set; } = null!;
    public IngredientUnit? IngredientUnit { get; set; }

    public ICollection<StockPackage> CreatedPackages { get; set; }
        = new List<StockPackage>();

    public ICollection<InventoryTransactionPackage> PackageMovements { get; set; }
        = new List<InventoryTransactionPackage>();
}
