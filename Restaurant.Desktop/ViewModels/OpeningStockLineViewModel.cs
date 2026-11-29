using CommunityToolkit.Mvvm.ComponentModel;
using Restaurant.BLL.DTOs;

namespace Restaurant.Desktop.ViewModels;

public sealed class OpeningStockLineViewModel : ObservableObject
{
    private int _quantity = 1;
    private IngredientUnitDto? _selectedUnit;
    private decimal _originalQuantity;
    private decimal _remainingQuantity;
    private decimal _totalValue;

    public int Quantity
    {
        get => _quantity;
        set => SetProperty(ref _quantity, value);
    }

    public IngredientUnitDto? SelectedUnit
    {
        get => _selectedUnit;
        set => SetProperty(ref _selectedUnit, value);
    }

    public decimal OriginalQuantity
    {
        get => _originalQuantity;
        set => SetProperty(ref _originalQuantity, value);
    }

    public decimal RemainingQuantity
    {
        get => _remainingQuantity;
        set => SetProperty(ref _remainingQuantity, value);
    }

    public decimal TotalValue
    {
        get => _totalValue;
        set => SetProperty(ref _totalValue, value);
    }
}
