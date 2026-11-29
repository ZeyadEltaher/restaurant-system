namespace Restaurant.BLL.DTOs;

public sealed class SaveMenuItemDto
{
    public int? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    public long PriceMinorUnits { get; set; }
    public bool IsActive { get; set; } = true;
}