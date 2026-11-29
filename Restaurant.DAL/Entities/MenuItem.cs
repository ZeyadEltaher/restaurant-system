namespace Restaurant.DAL.Entities;

public class MenuItem
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public string? ImagePath { get; set; }
    // Money is stored as integer minor units (piastres for EGP).
    public long PriceMinorUnits { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
}