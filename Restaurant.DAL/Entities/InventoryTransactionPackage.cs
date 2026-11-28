namespace Restaurant.DAL.Entities;

public class InventoryTransactionPackage
{
    public long InventoryTransactionId { get; set; }
    public long StockPackageId { get; set; }

    // Signed quantity movement in the ingredient's base unit.
    public long QuantityDelta { get; set; }

    // Signed value movement in piastres.
    public long InventoryValueDelta { get; set; }

    public InventoryTransaction InventoryTransaction { get; set; } = null!;
    public StockPackage StockPackage { get; set; } = null!;
}
