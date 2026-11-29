using CommunityToolkit.Mvvm.ComponentModel;
using Restaurant.BLL.DTOs;

namespace Restaurant.Desktop.ViewModels;

public sealed class PurchaseStockLineViewModel : ObservableObject
{
    private int _packageCount = 1;
    private IngredientUnitDto? _selectedUnit;
    private decimal _packageQuantity;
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
        set => SetProperty(ref _selectedUnit, value);
    }

    public decimal PackageQuantity
    {
        get => _packageQuantity;
        set
        {
            if (SetProperty(ref _packageQuantity, value))
                OnPropertyChanged(nameof(TotalQuantity));
        }
    }

    public decimal TotalValue
    {
        get => _totalValue;
        set => SetProperty(ref _totalValue, value);
    }

    public decimal TotalQuantity => PackageCount * PackageQuantity;
}
