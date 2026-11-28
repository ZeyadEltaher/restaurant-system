using System;

namespace Restaurant.Desktop.Models.Orders;

public sealed class OrderItemModel
{
    public int MenuItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
    public string? Notes { get; set; }
}