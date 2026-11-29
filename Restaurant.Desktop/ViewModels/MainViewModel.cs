using System;
using Microsoft.Extensions.DependencyInjection;

namespace Restaurant.Desktop.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IServiceScope _ingredientsScope;
    private readonly IServiceScope _unitsScope;
    private readonly IServiceScope _inventoryScope;

    public IngredientsViewModel Ingredients { get; }
    public UnitsViewModel Units { get; }
    public InventoryViewModel Inventory { get; }

    public MainViewModel(IServiceScopeFactory scopeFactory)
    {
        _ingredientsScope = scopeFactory.CreateScope();
        _unitsScope = scopeFactory.CreateScope();
        _inventoryScope = scopeFactory.CreateScope();

        Ingredients = _ingredientsScope.ServiceProvider
            .GetRequiredService<IngredientsViewModel>();

        Units = _unitsScope.ServiceProvider
            .GetRequiredService<UnitsViewModel>();

        Inventory = _inventoryScope.ServiceProvider
            .GetRequiredService<InventoryViewModel>();
    }

    public void Dispose()
    {
        _inventoryScope.Dispose();
        _unitsScope.Dispose();
        _ingredientsScope.Dispose();
    }
}
