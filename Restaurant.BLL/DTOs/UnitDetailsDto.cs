using Restaurant.DAL.Entities;

namespace Restaurant.BLL.DTOs;

public class UnitDetailsDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public UnitDimension? Dimension { get; set; }
    public bool IsSystem { get; set; }
}
