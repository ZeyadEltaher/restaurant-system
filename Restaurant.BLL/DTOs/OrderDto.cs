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