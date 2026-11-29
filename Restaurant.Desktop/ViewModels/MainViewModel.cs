using System;
using Microsoft.Extensions.DependencyInjection;

namespace Restaurant.Desktop.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IServiceScope _ingredientsScope;
    private readonly IServiceScope _unitsScope;
    private readonly IServiceScope _inventoryScope;
    private string? _startupError;
    private int _selectedTabIndex;

    public IngredientsViewModel Ingredients { get; }
    public UnitsViewModel Units { get; }
    public InventoryViewModel Inventory { get; }

    public string? StartupError
    {
        get => _startupError;
        set
        {
            if (SetProperty(ref _startupError, value))
                OnPropertyChanged(nameof(HasStartupError));
        }
    }

    public bool HasStartupError => !string.IsNullOrWhiteSpace(StartupError);

    public int SelectedTabIndex
    {
        get => _selectedTabIndex;
        set => SetProperty(ref _selectedTabIndex, value);
    }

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

        Inventory.ChangeStockSourceRequested += (_, _) => SelectedTabIndex = 0;
        Ingredients.CurrentStockSourceChanged += async (_, _) =>
            await Inventory.RefreshSelectedIngredientAsync();
    }

    public void Dispose()
    {
        _inventoryScope.Dispose();
        _unitsScope.Dispose();
        _ingredientsScope.Dispose();
    }
}
