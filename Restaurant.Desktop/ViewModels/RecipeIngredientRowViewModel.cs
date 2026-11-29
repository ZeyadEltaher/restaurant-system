using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Restaurant.BLL.DTOs;

namespace Restaurant.Desktop.ViewModels;

public sealed class RecipeIngredientRowViewModel : ObservableObject
{
    private IngredientListDto? _selectedIngredient;
    private IngredientUnitDto? _selectedUnit;
    private string _quantity = "1";
    private bool _isOptional;
    private string _preparationNote = string.Empty;
    public int UnitLoadVersion { get; set; }\n    public event EventHandler? IngredientChanged;
    public ObservableCollection<IngredientUnitDto> Units { get; } = [];
    public IngredientListDto? SelectedIngredient { get => _selectedIngredient; set { if (SetProperty(ref _selectedIngredient, value)) IngredientChanged?.Invoke(this, EventArgs.Empty); } }
    public IngredientUnitDto? SelectedUnit { get => _selectedUnit; set => SetProperty(ref _selectedUnit, value); }
    public string Quantity { get => _quantity; set => SetProperty(ref _quantity, value); }
    public bool IsOptional { get => _isOptional; set => SetProperty(ref _isOptional, value); }
    public string PreparationNote { get => _preparationNote; set => SetProperty(ref _preparationNote, value); }
}