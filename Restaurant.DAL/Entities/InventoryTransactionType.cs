namespace Restaurant.DAL.Entities;

public enum InventoryTransactionType
{
    OpeningStock = 1,
    Purchase = 2,
    Consumption = 3,
    Waste = 4,
    AdjustmentIn = 5,
    AdjustmentOut = 6,
    PurchaseReturn = 7,
    SalesReturn = 8,
    BalanceReset = 9
}
