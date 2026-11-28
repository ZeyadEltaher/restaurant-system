namespace Restaurant.DAL.Entities;

public class Unit
{
    public int Id { get; set; }
    public string Name { get; set; } = null!;
    public string Symbol { get; set; } = null!;
    public UnitDimension? Dimension { get; set; }
    public bool IsSystem { get; set; }

    public ICollection<IngredientUnit> IngredientUnits { get; set; }
        = new List<IngredientUnit>();
}
