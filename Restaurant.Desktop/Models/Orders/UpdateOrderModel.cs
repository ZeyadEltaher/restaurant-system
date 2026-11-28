using System.Collections.Generic;

namespace Restaurant.Desktop.Models.Orders;

public sealed class UpdateOrderModel
{
    public int OrderId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? TableNumber { get; set; }
    public List<OrderItemModel> Items { get; set; } = new();
    public string? Notes { get; set; }
}