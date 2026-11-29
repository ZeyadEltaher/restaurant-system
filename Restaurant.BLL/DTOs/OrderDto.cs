namespace Restaurant.BLL.DTOs;

public sealed class OrderDto
{
    public long Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public string Status { get; set; } = "";
    public string Type { get; set; } = "";
    public string? Notes { get; set; }
    public long SubtotalMinorUnits { get; set; }
    public long TotalMinorUnits { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public IReadOnlyList<OrderLineDto> Lines { get; set; } = [];
    public IReadOnlyList<OrderInventoryTransactionDto> InventoryTransactions { get; set; } = [];
}
public sealed class OrderLineDto
{
    public long Id { get; set; }
    public int MenuItemId { get; set; }
    public string MenuItemName { get; set; } = "";
    public long UnitPriceMinorUnits { get; set; }
    public int Quantity { get; set; }
    public long LineTotalMinorUnits { get; set; }
}
public sealed class OrderInventoryTransactionDto
{
    public long TransactionId { get; set; }
    public long OrderLineId { get; set; }
    public int IngredientId { get; set; }
    public string IngredientName { get; set; } = "";
    public long QuantityDelta { get; set; }
    public long InventoryValueDelta { get; set; }
    public IReadOnlyList<long> StockPackageIds { get; set; } = [];
    public string QuantityDisplay => $"{QuantityDelta / 1_000_000m:0.######}";
    public string ValueDisplay => $"{InventoryValueDelta / 100m:0.00} EGP";
    public string PackageDisplay => string.Join(", ", StockPackageIds.Select(x => $"#{x}"));
}
