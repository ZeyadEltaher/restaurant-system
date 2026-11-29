using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Restaurant.BLL.Services.Implementations;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Context;
using Restaurant.DAL.Database;
using Restaurant.DAL.Repositories.Implementations;
using Restaurant.DAL.Repositories.Interfaces;
using Restaurant.Desktop.ViewModels;

namespace Restaurant.Desktop.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRestaurantServices(
        this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(
                $"Data Source={RestaurantDatabasePath.GetPath()}"));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IIngredientService, IngredientService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IUnitService, UnitService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderService, OrderService>();

        services.AddTransient<IngredientsViewModel>();
        services.AddTransient<UnitsViewModel>();
        services.AddTransient<InventoryViewModel>();
        services.AddTransient<MenuViewModel>();
        services.AddTransient<OrdersViewModel>();

        return services;
    }
}
