namespace Restaurant.DAL.Entities;

public enum OrderStatus { Draft = 1, Confirmed = 2, Preparing = 3, Ready = 4, Completed = 5, Cancelled = 6 }
public enum OrderType { DineIn = 1, Takeaway = 2 }

public sealed class RestaurantOrder
{
    public long Id { get; set; }
    public string OrderNumber { get; set; } = null!;
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public OrderType Type { get; set; }
    public string? Notes { get; set; }
    public long SubtotalMinorUnits { get; set; }
    public long TotalMinorUnits { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? InventoryConsumedAtUtc { get; set; }
    public ICollection<RestaurantOrderLine> Lines { get; set; } = new List<RestaurantOrderLine>();
}

public sealed class RestaurantOrderLine
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int MenuItemId { get; set; }
    public string MenuItemNameSnapshot { get; set; } = null!;
    public long UnitPriceMinorUnitsSnapshot { get; set; }
    public int Quantity { get; set; }
    public long LineTotalMinorUnits { get; set; }
    public RestaurantOrder Order { get; set; } = null!;
    public MenuItem MenuItem { get; set; } = null!;
}