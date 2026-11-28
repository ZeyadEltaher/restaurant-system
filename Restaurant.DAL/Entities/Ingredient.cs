namespace Restaurant.DAL.Entities;

public class Ingredient
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int BaseUnitId { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAtUtc { get; set; }

    public Unit BaseUnit { get; set; } = null!;

    public ICollection<IngredientUnit> Units { get; set; }
        = new List<IngredientUnit>();

    public StockBalance? StockBalance { get; set; }

    public ICollection<InventoryTransaction> Transactions { get; set; }
        = new List<InventoryTransaction>();
}
