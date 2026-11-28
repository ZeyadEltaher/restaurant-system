using System.Collections.Generic;

namespace Restaurant.Desktop.Models.Orders;

public sealed class CreateOrderModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string? TableNumber { get; set; }
    public string OrderType { get; set; } = "DineIn";
    public List<OrderItemModel> Items { get; set; } = new();
    public string? Notes { get; set; }
}