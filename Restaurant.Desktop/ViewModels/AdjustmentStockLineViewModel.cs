using CommunityToolkit.Mvvm.ComponentModel;
using Restaurant.BLL.DTOs;

namespace Restaurant.Desktop.ViewModels;

public sealed class AdjustmentStockLineViewModel : ObservableObject
{
    private IngredientUnitDto? _selectedUnit;
    private decimal _quantity;
    private decimal _manualValue;

    public IngredientUnitDto? SelectedUnit
    {
        get => _selectedUnit;
        set => SetProperty(ref _selectedUnit, value);
    }

    public decimal Quantity
    {
        get => _quantity;
        set => SetProperty(ref _quantity, value);
    }

    public decimal ManualValue
    {
        get => _manualValue;
        set => SetProperty(ref _manualValue, value);
    }
}
