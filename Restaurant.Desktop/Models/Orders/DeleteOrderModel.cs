namespace Restaurant.Desktop.Models.Orders;

public sealed class DeleteOrderModel
{
    public int OrderId { get; set; }
    public string? Reason { get; set; }
}