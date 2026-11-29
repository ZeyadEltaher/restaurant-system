using Microsoft.EntityFrameworkCore;
using Restaurant.DAL.Entities;

namespace Restaurant.DAL.Context;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<RestaurantOrder> Orders => Set<RestaurantOrder>();
    public DbSet<RestaurantOrderLine> OrderLines => Set<RestaurantOrderLine>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<Recipe> Recipes => Set<Recipe>();
    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<IngredientUnit> IngredientUnits => Set<IngredientUnit>();
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();
    public DbSet<IngredientStockBalance> IngredientStockBalances
        => Set<IngredientStockBalance>();
    public DbSet<InventoryTransaction> InventoryTransactions
        => Set<InventoryTransaction>();
    public DbSet<StockPackage> StockPackages => Set<StockPackage>();
    public DbSet<InventoryTransactionPackage> InventoryTransactionPackages
        => Set<InventoryTransactionPackage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ApplicationDbContext).Assembly);
    }
}
