using System;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using System.Linq;
using Restaurant.DAL.Entities;
using CommunityToolkit.Mvvm.Input;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;

namespace Restaurant.Desktop.ViewModels;

public sealed class IngredientsViewModel : ViewModelBase
{
    private readonly IIngredientService _ingredientService;
    private readonly IUnitService _unitService;

    private bool _isLoading;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _successMessage;

    private string _createName = string.Empty;
    private int _createBaseUnitId;

    private IngredientListDto? _selectedIngredient;
    private IngredientDetailsDto? _selectedIngredientDetails;
    private string _editName = string.Empty;
    private int _selectionVersion;
    private int? _detailsIngredientId;
    private bool _isRefreshingIngredients;

    public event EventHandler? CurrentStockSourceChanged;
    public event EventHandler? IngredientDetailsChanged;

    private IngredientUnitDto? _selectedSourceUnit;
    private StockPackageDto? _selectedSourcePackage;
    private bool _isSourceChangePending;

    private string _addUnitName = string.Empty;
    private decimal _conversionFactor = 1;
    private bool _isPackaging;

    public IngredientsViewModel(IIngredientService ingredientService, IUnitService unitService)
    {
        _ingredientService = ingredientService;
        _unitService = unitService;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        CreateCommand = new AsyncRelayCommand(CreateAsync);
        UpdateCommand = new AsyncRelayCommand(UpdateAsync);
        ToggleActiveCommand = new AsyncRelayCommand(ToggleActiveAsync);
        AddUnitCommand = new AsyncRelayCommand(AddUnitAsync);

        SetCurrentStockSourceCommand =
            new AsyncRelayCommand(SetCurrentStockSourceAsync);

        ConfirmCurrentStockSourceCommand =
            new AsyncRelayCommand(ConfirmCurrentStockSourceAsync);

        CancelCurrentStockSourceCommand =
            new RelayCommand(CancelCurrentStockSource);
    }

    public ObservableCollection<IngredientListDto> Ingredients { get; } = [];
    public bool HasIngredients => Ingredients.Count > 0;
    public bool HasSelectedIngredient => SelectedIngredient is not null;

    public IAsyncRelayCommand LoadCommand { get; }
    public IAsyncRelayCommand CreateCommand { get; }
    public IAsyncRelayCommand UpdateCommand { get; }
    public IAsyncRelayCommand ToggleActiveCommand { get; }
    public IAsyncRelayCommand AddUnitCommand { get; }

    public ObservableCollection<IngredientUnitDto> SourceUnits { get; } = [];
    public ObservableCollection<StockPackageDto> SourcePackages { get; } = [];
    public ObservableCollection<StockPackageDto> OtherOpenedPackages { get; } = [];

    public IngredientUnitDto? SelectedSourceUnit
    {
        get => _selectedSourceUnit;
        set
        {
            if (SetProperty(ref _selectedSourceUnit, value))
            {
                SourcePackages.Clear();

                if (value is not null)
                {
                    foreach (var package in value.Packages.Where(
                                 package => package.Status != PackageStatus.Returned))
                        SourcePackages.Add(package);
                }

                SelectedSourcePackage = null;
            }
        }
    }

    public StockPackageDto? SelectedSourcePackage
    {
        get => _selectedSourcePackage;
        set => SetProperty(ref _selectedSourcePackage, value);
    }

    public bool IsSourceChangePending
    {
        get => _isSourceChangePending;
        private set => SetProperty(ref _isSourceChangePending, value);
    }

    public IAsyncRelayCommand SetCurrentStockSourceCommand { get; }
    public IAsyncRelayCommand ConfirmCurrentStockSourceCommand { get; }
    public IRelayCommand CancelCurrentStockSourceCommand { get; }

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public string CreateName
    {
        get => _createName;
        set => SetProperty(ref _createName, value);
    }

    public int CreateBaseUnitId
    {
        get => _createBaseUnitId;
        set => SetProperty(ref _createBaseUnitId, value);
    }

    public IngredientListDto? SelectedIngredient
    {
        get => _selectedIngredient;
        set
        {
            if (SetProperty(ref _selectedIngredient, value))
            {
                OnPropertyChanged(nameof(HasSelectedIngredient));
                EditName = value?.Name ?? string.Empty;

                if (_isRefreshingIngredients)
                    return;

                SelectedIngredientDetails = null;
                _detailsIngredientId = null;
                ClearMessages();
                _ = LoadSelectedIngredientDetailsAsync(value);
            }
        }
    }

    public IngredientDetailsDto? SelectedIngredientDetails
    {
        get => _selectedIngredientDetails;
        private set => SetProperty(ref _selectedIngredientDetails, value);
    }

    public string EditName
    {
        get => _editName;
        set => SetProperty(ref _editName, value);
    }

    public string AddUnitName
    {
        get => _addUnitName;
        set => SetProperty(ref _addUnitName, value);
    }

    public decimal ConversionFactor
    {
        get => _conversionFactor;
        set => SetProperty(ref _conversionFactor, value);
    }

    public bool IsPackaging
    {
        get => _isPackaging;
        set => SetProperty(ref _isPackaging, value);
    }

    public async Task LoadAsync()
    {
        var selectedIngredientId = SelectedIngredient?.Id;

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var result = await _ingredientService.GetAllAsync();

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            IngredientListDto? refreshedSelection = null;

            foreach (var ingredient in result.Data ?? [])
            {
                if (ingredient.Id == selectedIngredientId)
                    refreshedSelection = ingredient;
            }

            _isRefreshingIngredients = true;

            try
            {
                Ingredients.Clear();

                foreach (var ingredient in result.Data ?? [])
                    Ingredients.Add(ingredient);

                OnPropertyChanged(nameof(HasIngredients));
                SelectedIngredient = refreshedSelection;
            }
            finally
            {
                _isRefreshingIngredients = false;
            }

            if (SelectedIngredient is not null)
            {
                await LoadSelectedIngredientDetailsAsync(SelectedIngredient);
            }

        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine($"[Ingredients] Exception: {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task CreateAsync()
    {
        ClearMessages();

        IsBusy = true;

        try
        {
            var result = await _ingredientService.CreateAsync(
                new CreateIngredientDto
                {
                    Name = CreateName,
                    BaseUnitId = CreateBaseUnitId
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            SuccessMessage = result.Message;
            CreateName = string.Empty;

            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task RefreshSelectedIngredientAsync()
    {
        if (SelectedIngredient is not null)
            await LoadSelectedIngredientDetailsAsync(SelectedIngredient);
    }

    private async Task LoadSelectedIngredientDetailsAsync(
        IngredientListDto? ingredient)
    {
        var version = ++_selectionVersion;

        if (ingredient is null)
            return;

        try
        {
            var result = await _ingredientService.GetByIdAsync(ingredient.Id);

            if (version != _selectionVersion)
                return;

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            SelectedIngredientDetails = result.Data;
            InitializeCurrentStockSource();
            _detailsIngredientId = ingredient.Id;
        }
        catch (Exception ex)
        {
            if (version == _selectionVersion)
            {
                ErrorMessage = ex.Message;
                Console.WriteLine(
                    $"[Ingredients] Details exception: {ex}");
            }
        }
    }

    private async Task UpdateAsync()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        IsBusy = true;

        try
        {
            var result = await _ingredientService.UpdateAsync(
                new UpdateIngredientDto
                {
                    Id = SelectedIngredient.Id,
                    Name = EditName
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            SuccessMessage = result.Message;

            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ToggleActiveAsync()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        IsBusy = true;

        try
        {
            var newStatus = !SelectedIngredient.IsActive;

            var result = await _ingredientService.SetActiveAsync(
                SelectedIngredient.Id,
                newStatus);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            SuccessMessage = result.Message;

            await LoadAsync();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task AddUnitAsync()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (string.IsNullOrWhiteSpace(AddUnitName))
        {
            ErrorMessage = "Unit name is required.";
            return;
        }

        var unitName = AddUnitName.Trim();
        if (unitName.Length > 100)
        {
            ErrorMessage = "Unit name cannot exceed 100 characters.";
            return;
        }

        IsBusy = true;

        try
        {
            var unitsResult = await _unitService.GetAllAsync();
            if (!unitsResult.IsSuccess)
            {
                ErrorMessage = unitsResult.Message;
                return;
            }

            var existingUnit = (unitsResult.Data ?? [])
                .FirstOrDefault(x => string.Equals(x.Name.Trim(), unitName,
                    StringComparison.OrdinalIgnoreCase));

            int unitId;
            if (existingUnit is not null)
            {
                unitId = existingUnit.Id;
            }
            else
            {
                var existingSymbols = (unitsResult.Data ?? [])
                    .Select(x => x.Symbol.Trim())
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var symbolBase = unitName.Length <= 20 ? unitName : unitName[..20];
                var symbol = symbolBase;
                var suffix = 2;

                while (existingSymbols.Contains(symbol))
                {
                    var suffixText = suffix.ToString();
                    var prefixLength = Math.Max(1, 20 - suffixText.Length);
                    symbol = (symbolBase.Length > prefixLength
                        ? symbolBase[..prefixLength]
                        : symbolBase) + suffixText;
                    suffix++;
                }

                var createUnitResult = await _unitService.CreateAsync(
                    new CreateUnitDto { Name = unitName, Symbol = symbol });
                if (!createUnitResult.IsSuccess)
                {
                    ErrorMessage = createUnitResult.Message;
                    return;
                }
                unitId = createUnitResult.Data;
            }

            var result = await _ingredientService.AddUnitAsync(
                new AddIngredientUnitDto
                {
                    IngredientId = SelectedIngredient.Id,
                    UnitId = unitId,
                    ConversionFactor = ConversionFactor,
                    IsPackaging = IsPackaging
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            SuccessMessage = result.Message;

            AddUnitName = string.Empty;
            ConversionFactor = 1;
            IsPackaging = false;

            await LoadSelectedIngredientDetailsAsync(SelectedIngredient);
            IngredientDetailsChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void InitializeCurrentStockSource()
    {
        SourceUnits.Clear();
        SourcePackages.Clear();
        OtherOpenedPackages.Clear();

        IsSourceChangePending = false;

        var details = SelectedIngredientDetails;

        if (details is null)
        {
            SelectedSourceUnit = null;
            SelectedSourcePackage = null;
            return;
        }

        foreach (var unit in details.Units.Where(x => x.IsPackaging))
            SourceUnits.Add(unit);

        var currentPackageId = details.CurrentStockPackageId;

        if (currentPackageId is null)
        {
            SelectedSourceUnit = null;
            SelectedSourcePackage = null;
            return;
        }

        var currentUnit = SourceUnits.FirstOrDefault(
            x => x.Packages.Any(p => p.Id == currentPackageId));

        SelectedSourceUnit = currentUnit;

        SelectedSourcePackage = currentUnit?.Packages.FirstOrDefault(
            p => p.Id == currentPackageId);
    }

    private async Task SetCurrentStockSourceAsync()
    {
        ClearMessages();

        if (SelectedIngredientDetails is null ||
            SelectedSourceUnit is null ||
            SelectedSourcePackage is null)
        {
            ErrorMessage = "Select a packaging unit and a stock package.";
            return;
        }

        if (SelectedSourcePackage.IngredientUnitId !=
            SelectedSourceUnit.IngredientUnitId)
        {
            ErrorMessage = "The selected package does not belong to this unit.";
            return;
        }

        if (SelectedIngredientDetails.CurrentStockPackageId ==
            SelectedSourcePackage.Id)
        {
            SuccessMessage = "This package is already the current stock source.";
            return;
        }

        OtherOpenedPackages.Clear();

        foreach (var package in SelectedIngredientDetails.Units
                     .Where(x => x.IsPackaging)
                     .SelectMany(x => x.Packages))
        {
            if (package.Id != SelectedSourcePackage.Id &&
                package.Status == PackageStatus.Opened)
            {
                OtherOpenedPackages.Add(package);
            }
        }

        if (OtherOpenedPackages.Count > 0)
        {
            IsSourceChangePending = true;
            return;
        }

        await SaveCurrentStockSourceAsync();
    }

    private async Task ConfirmCurrentStockSourceAsync()
    {
        if (!IsSourceChangePending)
            return;

        await SaveCurrentStockSourceAsync();
    }

    private void CancelCurrentStockSource()
    {
        IsSourceChangePending = false;
        OtherOpenedPackages.Clear();
        InitializeCurrentStockSource();
    }

    private async Task SaveCurrentStockSourceAsync()
    {
        if (SelectedIngredient is null || SelectedSourcePackage is null)
            return;

        IsBusy = true;
        IsSourceChangePending = false;
        ClearMessages();

        try
        {
            var result = await _ingredientService.SetCurrentStockPackageAsync(
                new SetCurrentStockPackageDto
                {
                    IngredientId = SelectedIngredient.Id,
                    StockPackageId = SelectedSourcePackage.Id
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            SuccessMessage = result.Message;
            OtherOpenedPackages.Clear();

            await LoadSelectedIngredientDetailsAsync(SelectedIngredient);
            CurrentStockSourceChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ClearMessages()
    {
        ErrorMessage = null;
        SuccessMessage = null;
    }
}
