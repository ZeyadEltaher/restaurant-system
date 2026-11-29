using Restaurant.DAL.Entities;

namespace Restaurant.BLL.DTOs;

public sealed class InventoryTransactionDto
{
    public long Id { get; set; }
    public InventoryTransactionType Type { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string BaseUnitSymbol { get; set; } = string.Empty;
    public decimal? UnitQuantityDelta { get; set; }
    public decimal BaseQuantityDelta { get; set; }
    public decimal InventoryValueDelta { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? Notes { get; set; }
    public List<long> StockPackageIds { get; set; } = [];

    public string QuantityDisplay => $"{BaseQuantityDelta:0.######} {BaseUnitSymbol}";
    public string ValueDisplay => $"{InventoryValueDelta:0.00} EGP";
    public string PackageDisplay => StockPackageIds.Count == 0
        ? "No package movement"
        : string.Join(", ", StockPackageIds.Select(id => $"#{id}"));
}
