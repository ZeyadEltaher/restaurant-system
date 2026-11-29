namespace Restaurant.BLL.DTOs;

public sealed class SaveOrderDto
{
    public long? Id { get; set; }
    public int Type { get; set; } = 2;
    public string? Notes { get; set; }
    public List<SaveOrderLineDto> Lines { get; set; } = [];
}
public sealed class SaveOrderLineDto
{
    public int MenuItemId { get; set; }
    public int Quantity { get; set; }
}