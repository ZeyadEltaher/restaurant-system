using System;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace Restaurant.Desktop.ViewModels;

public sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly IServiceScope _ingredientsScope;
    private readonly IServiceScope _unitsScope;
    private readonly IServiceScope _inventoryScope;
    private readonly IServiceScope _menuScope;
    private readonly IServiceScope _ordersScope;
    private string? _startupError;
    private int _selectedTabIndex;
    private bool _isSyncingIngredientSelection;

    public IngredientsViewModel Ingredients { get; }
    public UnitsViewModel Units { get; }
    public InventoryViewModel Inventory { get; }
    public MenuViewModel Menu { get; }
    public OrdersViewModel Orders { get; }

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
        _menuScope = scopeFactory.CreateScope();
        _ordersScope = scopeFactory.CreateScope();

        Ingredients = _ingredientsScope.ServiceProvider
            .GetRequiredService<IngredientsViewModel>();

        Units = _unitsScope.ServiceProvider
            .GetRequiredService<UnitsViewModel>();

        Menu = _menuScope.ServiceProvider.GetRequiredService<MenuViewModel>();

        Orders = _ordersScope.ServiceProvider.GetRequiredService<OrdersViewModel>();

        Inventory = _inventoryScope.ServiceProvider
            .GetRequiredService<InventoryViewModel>();

        Inventory.ChangeStockSourceRequested += (_, _) => SelectedTabIndex = 0;
        Ingredients.CurrentStockSourceChanged += async (_, _) =>
            await Inventory.RefreshSelectedIngredientAsync();
        Ingredients.IngredientDetailsChanged += async (_, _) =>
            await Inventory.RefreshSelectedIngredientAsync();
        Inventory.InventoryDataChanged += async (_, _) =>
            await Ingredients.RefreshSelectedIngredientAsync();

        Inventory.PropertyChanged += (_, args) =>
        {
            if (_isSyncingIngredientSelection ||
                args.PropertyName != nameof(InventoryViewModel.SelectedIngredient))
                return;

            var selected = Inventory.SelectedIngredient;
            var matching = selected is null
                ? null
                : Ingredients.Ingredients.FirstOrDefault(x => x.Id == selected.Id);

            if (ReferenceEquals(Ingredients.SelectedIngredient, matching))
                return;

            _isSyncingIngredientSelection = true;
            Ingredients.SelectedIngredient = matching;
            _isSyncingIngredientSelection = false;
        };

        Ingredients.PropertyChanged += (_, args) =>
        {
            if (_isSyncingIngredientSelection ||
                args.PropertyName != nameof(IngredientsViewModel.SelectedIngredient))
                return;

            var selected = Ingredients.SelectedIngredient;
            var matching = selected is null
                ? null
                : Inventory.Ingredients.FirstOrDefault(x => x.Id == selected.Id);

            if (ReferenceEquals(Inventory.SelectedIngredient, matching))
                return;

            _isSyncingIngredientSelection = true;
            Inventory.SelectedIngredient = matching;
            _isSyncingIngredientSelection = false;
        };
    }

    public void Dispose()
    {
        _ordersScope.Dispose();
        _menuScope.Dispose();
        _inventoryScope.Dispose();
        _unitsScope.Dispose();
        _ingredientsScope.Dispose();
    }
}
