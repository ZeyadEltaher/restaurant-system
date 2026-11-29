using CommunityToolkit.Mvvm.ComponentModel;
using Restaurant.BLL.DTOs;

namespace Restaurant.Desktop.ViewModels;

public sealed class PurchaseStockLineViewModel : ObservableObject
{
    private int _packageCount = 1;
    private IngredientUnitDto? _selectedUnit;
    private decimal _totalValue;

    public int PackageCount
    {
        get => _packageCount;
        set
        {
            if (SetProperty(ref _packageCount, value))
                OnPropertyChanged(nameof(TotalQuantity));
        }
    }

    public IngredientUnitDto? SelectedUnit
    {
        get => _selectedUnit;
        set
        {
            if (SetProperty(ref _selectedUnit, value))
                OnPropertyChanged(nameof(TotalQuantity));
        }
    }

    public decimal TotalValue
    {
        get => _totalValue;
        set => SetProperty(ref _totalValue, value);
    }

    public decimal TotalQuantity =>
        PackageCount * (SelectedUnit?.ConversionFactor ?? 0m);
}
