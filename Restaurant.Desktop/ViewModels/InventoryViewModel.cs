using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;

namespace Restaurant.Desktop.ViewModels;

public sealed class InventoryViewModel : ViewModelBase
{
    private readonly IIngredientService _ingredientService;
    private readonly IInventoryService _inventoryService;

    private bool _isLoading;
    private bool _isLoadingDetails;
    private bool _isBusy;
    private string? _errorMessage;
    private string? _successMessage;
    private string _notes = string.Empty;
    private IngredientUnitDto? _consumeSelectedUnit;
    private decimal _consumeQuantity;
    private IngredientUnitDto? _wasteSelectedUnit;
    private decimal _wasteQuantity;

    private IngredientListDto? _selectedIngredient;
    private IngredientDetailsDto? _selectedIngredientDetails;
    private int _selectionVersion;
    private string? _shortageWarningMessage;
    private string? _pendingShortageAction;
    private StockPackageDto? _selectedReturnPackage;
    private string _transactionSearchText = string.Empty;

    public InventoryViewModel(
        IIngredientService ingredientService,
        IInventoryService inventoryService)
    {
        _ingredientService = ingredientService;
        _inventoryService = inventoryService;

        LoadCommand = new AsyncRelayCommand(LoadAsync);
        AddOpeningStockLineCommand = new RelayCommand(AddOpeningStockLine);
        RemoveOpeningStockLineCommand =
            new RelayCommand<OpeningStockLineViewModel>(RemoveOpeningStockLine);
        OpenStockCommand = new AsyncRelayCommand(OpenStockAsync);

        AddPurchaseStockLineCommand = new RelayCommand(AddPurchaseStockLine);
        RemovePurchaseStockLineCommand =
            new RelayCommand<PurchaseStockLineViewModel>(RemovePurchaseStockLine);
        PurchaseCommand = new AsyncRelayCommand(PurchaseAsync);

        AddAdjustmentInLineCommand = new RelayCommand(AddAdjustmentInLine);
        RemoveAdjustmentInLineCommand =
            new RelayCommand<AdjustmentStockLineViewModel>(RemoveAdjustmentInLine);
        AdjustmentInCommand =
            new AsyncRelayCommand(() => AdjustAsync(isIncrease: true));

        AddAdjustmentOutLineCommand = new RelayCommand(AddAdjustmentOutLine);
        RemoveAdjustmentOutLineCommand =
            new RelayCommand<AdjustmentStockLineViewModel>(RemoveAdjustmentOutLine);
        AdjustmentOutCommand =
            new AsyncRelayCommand(() => AdjustAsync(isIncrease: false));

        ConsumeCommand = new AsyncRelayCommand(() => RemoveStockAsync(false));
        WasteCommand = new AsyncRelayCommand(() => RemoveStockAsync(true));
        ContinueShortageCommand = new AsyncRelayCommand(ContinueShortageAsync);
        ChangeStockSourceCommand = new RelayCommand(ChangeStockSource);
        PurchaseReturnCommand = new AsyncRelayCommand(PurchaseReturnAsync);
    }

    public ObservableCollection<IngredientListDto> Ingredients { get; } = [];
    public bool HasIngredients => Ingredients.Count > 0;
    public bool HasSelectedIngredient => SelectedIngredient is not null;
    public ObservableCollection<IngredientUnitDto> IngredientUnits { get; } = [];
    public ObservableCollection<IngredientUnitDto> MeasurementUnits { get; } = [];
    public ObservableCollection<IngredientUnitDto> PackagingUnits { get; } = [];
    public ObservableCollection<OpeningStockLineViewModel> OpeningStockLines { get; } = [];
    public ObservableCollection<PurchaseStockLineViewModel> PurchaseStockLines { get; } = [];
    public ObservableCollection<AdjustmentStockLineViewModel> AdjustmentInLines { get; } = [];
    public ObservableCollection<AdjustmentStockLineViewModel> AdjustmentOutLines { get; } = [];
    public ObservableCollection<StockPackageDto> ReturnablePackages { get; } = [];
    public ObservableCollection<InventoryTransactionDto> Transactions { get; } = [];
    public ObservableCollection<InventoryTransactionDto> FilteredTransactions { get; } = [];

    public StockPackageDto? SelectedReturnPackage
    {
        get => _selectedReturnPackage;
        set => SetProperty(ref _selectedReturnPackage, value);
    }

    public string TransactionSearchText
    {
        get => _transactionSearchText;
        set
        {
            if (SetProperty(ref _transactionSearchText, value))
                ApplyTransactionFilter();
        }
    }

    private void ApplyTransactionFilter()
    {
        var query = TransactionSearchText.Trim();
        FilteredTransactions.Clear();

        foreach (var transaction in Transactions)
        {
            if (string.IsNullOrWhiteSpace(query) ||
                transaction.Type.ToString().Contains(query, StringComparison.OrdinalIgnoreCase) ||
                transaction.UnitName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                (transaction.Notes?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false) ||
                transaction.QuantityDisplay.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                transaction.ValueDisplay.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                transaction.PackageDisplay.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                FilteredTransactions.Add(transaction);
            }
        }
    }



    public IAsyncRelayCommand LoadCommand { get; }
    public IRelayCommand AddOpeningStockLineCommand { get; }
    public IRelayCommand<OpeningStockLineViewModel> RemoveOpeningStockLineCommand { get; }
    public IAsyncRelayCommand OpenStockCommand { get; }

    public IRelayCommand AddPurchaseStockLineCommand { get; }
    public IRelayCommand<PurchaseStockLineViewModel> RemovePurchaseStockLineCommand { get; }
    public IAsyncRelayCommand PurchaseCommand { get; }
    public IAsyncRelayCommand PurchaseReturnCommand { get; }

    public IRelayCommand AddAdjustmentInLineCommand { get; }
    public IRelayCommand<AdjustmentStockLineViewModel> RemoveAdjustmentInLineCommand { get; }
    public IAsyncRelayCommand AdjustmentInCommand { get; }

    public IRelayCommand AddAdjustmentOutLineCommand { get; }
    public IRelayCommand<AdjustmentStockLineViewModel> RemoveAdjustmentOutLineCommand { get; }
    public IAsyncRelayCommand AdjustmentOutCommand { get; }

    public IAsyncRelayCommand ConsumeCommand { get; }
    public IAsyncRelayCommand WasteCommand { get; }
    public IAsyncRelayCommand ContinueShortageCommand { get; }
    public IRelayCommand ChangeStockSourceCommand { get; }

    public event EventHandler? ChangeStockSourceRequested;
    public event EventHandler? InventoryDataChanged;

    public string? ShortageWarningMessage
    {
        get => _shortageWarningMessage;
        private set => SetProperty(ref _shortageWarningMessage, value);
    }

    public bool HasShortageWarning => !string.IsNullOrWhiteSpace(ShortageWarningMessage);

    public bool IsLoading
    {
        get => _isLoading;
        private set => SetProperty(ref _isLoading, value);
    }

    public bool IsLoadingDetails
    {
        get => _isLoadingDetails;
        private set => SetProperty(ref _isLoadingDetails, value);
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

    public string Notes
    {
        get => _notes;
        set => SetProperty(ref _notes, value);
    }

    public IngredientUnitDto? ConsumeSelectedUnit
    {
        get => _consumeSelectedUnit;
        set => SetProperty(ref _consumeSelectedUnit, value);
    }

    public decimal ConsumeQuantity
    {
        get => _consumeQuantity;
        set => SetProperty(ref _consumeQuantity, value);
    }

    public IngredientUnitDto? WasteSelectedUnit
    {
        get => _wasteSelectedUnit;
        set => SetProperty(ref _wasteSelectedUnit, value);
    }

    public decimal WasteQuantity
    {
        get => _wasteQuantity;
        set => SetProperty(ref _wasteQuantity, value);
    }

    public IngredientListDto? SelectedIngredient
    {
        get => _selectedIngredient;
        set
        {
            if (!SetProperty(ref _selectedIngredient, value))
                return;

            OnPropertyChanged(nameof(HasSelectedIngredient));
            SelectedIngredientDetails = null;
            _pendingShortageAction = null;
            ShortageWarningMessage = null;
            OnPropertyChanged(nameof(HasShortageWarning));
            IngredientUnits.Clear();
            MeasurementUnits.Clear();
            PackagingUnits.Clear();
            OpeningStockLines.Clear();
            PurchaseStockLines.Clear();
            AdjustmentInLines.Clear();
            AdjustmentOutLines.Clear();
            ReturnablePackages.Clear();
            Transactions.Clear();
            FilteredTransactions.Clear();
            TransactionSearchText = string.Empty;
            SelectedReturnPackage = null;
            ConsumeSelectedUnit = null;
            ConsumeQuantity = 0;
            WasteSelectedUnit = null;
            WasteQuantity = 0;
            ClearMessages();

            _ = LoadSelectedIngredientDetailsAsync(value);
        }
    }

    public IngredientDetailsDto? SelectedIngredientDetails
    {
        get => _selectedIngredientDetails;
        private set => SetProperty(ref _selectedIngredientDetails, value);
    }

    public bool HasOpeningStock =>
        SelectedIngredientDetails?.HasOpeningStock ?? false;

    public bool CanOpenStock =>
        SelectedIngredient is not null &&
        SelectedIngredient.IsActive &&
        SelectedIngredientDetails is not null &&
        !HasOpeningStock &&
        OpeningStockLines.Count > 0;

    public async Task LoadAsync()
    {
        var selectedId = SelectedIngredient?.Id;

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

            Ingredients.Clear();

            IngredientListDto? refreshedSelection = null;

            foreach (var ingredient in result.Data ?? [])
            {
                Ingredients.Add(ingredient);

                if (ingredient.Id == selectedId)
                    refreshedSelection = ingredient;
            }

            OnPropertyChanged(nameof(HasIngredients));
            SelectedIngredient = refreshedSelection;

        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine($"[Inventory] Exception: {ex}");
        }
        finally
        {
            IsLoading = false;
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

        IsLoadingDetails = true;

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

            IngredientUnits.Clear();
            MeasurementUnits.Clear();
            PackagingUnits.Clear();
            ReturnablePackages.Clear();

            foreach (var unit in result.Data!.Units)
            {
                IngredientUnits.Add(unit);

                if (unit.IsPackaging)
                {
                    PackagingUnits.Add(unit);

                    foreach (var package in unit.Packages)
                    {
                        if (package.Id != result.Data.CurrentStockPackageId &&
                            package.RemainingQuantity > 0 &&
                            package.Status is Restaurant.DAL.Entities.PackageStatus.Opened
                                or Restaurant.DAL.Entities.PackageStatus.Unopened)
                        {
                            ReturnablePackages.Add(package);
                        }
                    }
                }
                else
                {
                    MeasurementUnits.Add(unit);
                }
            }

            SelectedReturnPackage = ReturnablePackages.FirstOrDefault();

            var history = await _inventoryService.GetTransactionsAsync(ingredient.Id);
            if (version != _selectionVersion)
                return;

            Transactions.Clear();
            if (history.IsSuccess)
            {
                foreach (var transaction in history.Data ?? [])
                    Transactions.Add(transaction);
            }
            else
            {
                ErrorMessage = history.Message;
            }
            ApplyTransactionFilter();

        }
        catch (Exception ex)
        {
            if (version == _selectionVersion)
                ErrorMessage = ex.Message;
        }
        finally
        {
            if (version == _selectionVersion)
                IsLoadingDetails = false;
        }
    }

    private void AddOpeningStockLine()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (HasOpeningStock)
        {
            ErrorMessage = "Opening stock has already been recorded.";
            return;
        }

        if (PackagingUnits.Count == 0)
        {
            ErrorMessage = "This ingredient has no packaging units.";
            return;
        }

        OpeningStockLines.Add(new OpeningStockLineViewModel
        {
            SelectedUnit = PackagingUnits[0]
        });
    }

    private void RemoveOpeningStockLine(
        OpeningStockLineViewModel? line)
    {
        if (line is not null)
            OpeningStockLines.Remove(line);
    }

    private void AddPurchaseStockLine()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = "Cannot purchase stock for an inactive ingredient.";
            return;
        }

        if (PackagingUnits.Count == 0)
        {
            ErrorMessage = "This ingredient has no packaging units.";
            return;
        }

        PurchaseStockLines.Add(new PurchaseStockLineViewModel
        {
            SelectedUnit = PackagingUnits[0]
        });
    }

    private void RemovePurchaseStockLine(PurchaseStockLineViewModel? line)
    {
        if (line is not null)
            PurchaseStockLines.Remove(line);
    }

    private void AddAdjustmentInLine()
    {
        AddAdjustmentLine(AdjustmentInLines);
    }

    private void AddAdjustmentOutLine()
    {
        AddAdjustmentLine(AdjustmentOutLines);
    }

    private void AddAdjustmentLine(
        ObservableCollection<AdjustmentStockLineViewModel> lines)
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = "Cannot adjust stock for an inactive ingredient.";
            return;
        }

        if (MeasurementUnits.Count == 0)
        {
            ErrorMessage = "This ingredient has no measurement units configured.";
            return;
        }

        lines.Add(new AdjustmentStockLineViewModel
        {
            SelectedUnit = MeasurementUnits[0]
        });
    }

    private void RemoveAdjustmentInLine(
        AdjustmentStockLineViewModel? line)
    {
        if (line is not null)
            AdjustmentInLines.Remove(line);
    }

    private void RemoveAdjustmentOutLine(
        AdjustmentStockLineViewModel? line)
    {
        if (line is not null)
            AdjustmentOutLines.Remove(line);
    }

    private async Task RemoveStockAsync(bool isWaste, bool continueDespiteShortage = false)
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (SelectedIngredientDetails is null)
        {
            ErrorMessage = "Ingredient details are not loaded yet.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = isWaste
                ? "Cannot record waste for an inactive ingredient."
                : "Cannot consume stock for an inactive ingredient.";
            return;
        }

        var unit = isWaste ? WasteSelectedUnit : ConsumeSelectedUnit;
        var quantity = isWaste ? WasteQuantity : ConsumeQuantity;

        if (unit is null ||
            quantity <= 0 ||
            unit.ConversionFactor <= 0 ||
            !MeasurementUnits.Any(x =>
                x.IngredientUnitId == unit.IngredientUnitId))
        {
            ErrorMessage = isWaste
                ? "Check the waste unit and quantity."
                : "Check the consumption unit and quantity.";
            return;
        }

        decimal baseQuantity;
        try
        {
            baseQuantity = checked(quantity * unit.ConversionFactor);
        }
        catch (OverflowException)
        {
            ErrorMessage = "The converted quantity exceeds the supported range.";
            return;
        }

        // BLL accepts base quantities with at most six decimal places.
        if (baseQuantity <= 0 ||
            baseQuantity != decimal.Round(baseQuantity, 6))
        {
            ErrorMessage =
                "The converted quantity must have at most 6 decimal places.";
            return;
        }

        var currentPackage = GetCurrentStockPackage();
        if (currentPackage is null)
        {
            ErrorMessage = "Select a Current Stock Source in the Ingredients tab first.";
            return;
        }

        long requestedScaledQuantity;
        try
        {
            requestedScaledQuantity = decimal.ToInt64(
                baseQuantity * 1_000_000m);
        }
        catch (OverflowException)
        {
            ErrorMessage = "The requested quantity exceeds the supported range.";
            return;
        }

        var availableQuantity = Math.Max(0L, currentPackage.RemainingQuantity);

        if (!continueDespiteShortage && requestedScaledQuantity > availableQuantity)
        {
            _pendingShortageAction = isWaste ? "Waste" : "Consumption";
            ShortageWarningMessage =
                $"The current package has {availableQuantity / 1_000_000m:0.######} {currentPackage.BaseUnitSymbol} remaining, but this operation needs {baseQuantity:0.######} {currentPackage.BaseUnitSymbol}. You can change the source or continue anyway. Any shortage will stay on this same package at zero additional cost.";
            OnPropertyChanged(nameof(HasShortageWarning));
            return;
        }

        ShortageWarningMessage = null;
        OnPropertyChanged(nameof(HasShortageWarning));

        IsBusy = true;

        try
        {
            var result = isWaste
                ? await _inventoryService.WasteAsync(new WasteIngredientDto
                {
                    IngredientId = SelectedIngredient.Id,
                    IngredientUnitId = unit.IngredientUnitId,
                    BaseQuantity = baseQuantity,
                    Notes = Notes
                })
                : await _inventoryService.ConsumeAsync(new ConsumeIngredientDto
                {
                    IngredientId = SelectedIngredient.Id,
                    IngredientUnitId = unit.IngredientUnitId,
                    BaseQuantity = baseQuantity,
                    Notes = Notes
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            var message = result.Message;
            Notes = string.Empty;

            if (isWaste)
            {
                WasteSelectedUnit = null;
                WasteQuantity = 0;
            }
            else
            {
                ConsumeSelectedUnit = null;
                ConsumeQuantity = 0;
            }

            await LoadAsync();
            InventoryDataChanged?.Invoke(this, EventArgs.Empty);
            SuccessMessage = message;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine(
                $"[Inventory] {(isWaste ? "Waste" : "Consumption")} exception: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task AdjustAsync(bool isIncrease, bool continueDespiteShortage = false)
    {
        ClearMessages();

        var lines = isIncrease ? AdjustmentInLines : AdjustmentOutLines;

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (SelectedIngredientDetails is null)
        {
            ErrorMessage = "Ingredient details are not loaded yet.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = "Cannot adjust stock for an inactive ingredient.";
            return;
        }

        if (lines.Count == 0)
        {
            ErrorMessage = "Add at least one adjustment line.";
            return;
        }

        foreach (var line in lines)
        {
            if (line.SelectedUnit is null ||
                line.Quantity <= 0 ||
                !MeasurementUnits.Any(unit =>
                    unit.IngredientUnitId == line.SelectedUnit.IngredientUnitId))
            {
                ErrorMessage = "Check the adjustment line values.";
                return;
            }
        }

        if (!isIncrease)
        {
            var currentPackage = GetCurrentStockPackage();
            if (currentPackage is null)
            {
                ErrorMessage = "Select a Current Stock Source in the Ingredients tab first.";
                return;
            }

            decimal requiredQuantity;
            long requestedScaledQuantity;
            try
            {
                requiredQuantity = lines.Aggregate(
                    0m,
                    (sum, line) => checked(
                        sum + checked(line.Quantity * line.SelectedUnit!.ConversionFactor)));
                requestedScaledQuantity = decimal.ToInt64(
                    requiredQuantity * 1_000_000m);
            }
            catch (OverflowException)
            {
                ErrorMessage = "The adjustment quantity exceeds the supported range.";
                return;
            }

            var availableQuantity = Math.Max(0L, currentPackage.RemainingQuantity);

            if (!continueDespiteShortage && requestedScaledQuantity > availableQuantity)
            {
                _pendingShortageAction = "AdjustmentOut";
                ShortageWarningMessage =
                    $"The current package has {availableQuantity / 1_000_000m:0.######} {currentPackage.BaseUnitSymbol} remaining, but this adjustment removes {requiredQuantity:0.######} {currentPackage.BaseUnitSymbol}. You can change the source or continue anyway. The shortage will remain on this same package at zero additional cost.";
                OnPropertyChanged(nameof(HasShortageWarning));
                return;
            }
        }

        ShortageWarningMessage = null;
        OnPropertyChanged(nameof(HasShortageWarning));

        IsBusy = true;

        try
        {
            var dto = new AdjustStockDto
            {
                IngredientId = SelectedIngredient.Id,
                Notes = Notes,
                Lines = lines.Select(line => new AdjustmentStockLineDto
                {
                    IngredientUnitId = line.SelectedUnit!.IngredientUnitId,
                    Quantity = line.Quantity,
                    ManualValue = line.ManualValue
                }).ToList()
            };

            var result = isIncrease
                ? await _inventoryService.AdjustmentInAsync(dto)
                : await _inventoryService.AdjustmentOutAsync(dto);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            var message = result.Message;

            Notes = string.Empty;
            lines.Clear();

            await LoadAsync();
            InventoryDataChanged?.Invoke(this, EventArgs.Empty);

            SuccessMessage = message;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine(
                $"[Inventory] Adjustment {(isIncrease ? "in" : "out")} exception: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task PurchaseAsync()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (SelectedIngredientDetails is null)
        {
            ErrorMessage = "Ingredient details are not loaded yet.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = "Cannot purchase stock for an inactive ingredient.";
            return;
        }

        if (PurchaseStockLines.Count == 0)
        {
            ErrorMessage = "Add at least one purchase package group.";
            return;
        }

        foreach (var line in PurchaseStockLines)
        {
            if (line.PackageCount <= 0 ||
                line.SelectedUnit is null ||
                !line.SelectedUnit.IsPackaging ||
                line.SelectedUnit.ConversionFactor <= 0 ||
                line.TotalValue < 0)
            {
                ErrorMessage = "Check the purchase package group values.";
                return;
            }
        }

        IsBusy = true;

        try
        {
            var dto = new PurchaseStockDto
            {
                IngredientId = SelectedIngredient.Id,
                Notes = Notes,
                Lines = PurchaseStockLines.Select(line => new PurchaseStockLineDto
                {
                    IngredientUnitId = line.SelectedUnit!.IngredientUnitId,
                    PackageCount = line.PackageCount,
                    TotalValue = line.TotalValue
                }).ToList()
            };

            var result = await _inventoryService.PurchaseAsync(dto);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            var message = result.Message;

            Notes = string.Empty;
            PurchaseStockLines.Clear();

            await LoadAsync();
            InventoryDataChanged?.Invoke(this, EventArgs.Empty);

            SuccessMessage = message;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine($"[Inventory] Purchase exception: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task PurchaseReturnAsync()
    {
        ClearMessages();

        if (SelectedIngredient is null || SelectedIngredientDetails is null)
        {
            ErrorMessage = "Select an ingredient and wait for its details to load.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = "Cannot return stock for an inactive ingredient.";
            return;
        }

        if (SelectedReturnPackage is null)
        {
            ErrorMessage = "Select a non-current package with positive remaining stock.";
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _inventoryService.PurchaseReturnAsync(
                new PurchaseReturnDto
                {
                    IngredientId = SelectedIngredient.Id,
                    StockPackageId = SelectedReturnPackage.Id,
                    Notes = Notes
                });

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            var message = result.Message;
            Notes = string.Empty;
            SelectedReturnPackage = null;
            await LoadAsync();
            InventoryDataChanged?.Invoke(this, EventArgs.Empty);
            SuccessMessage = message;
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

    private async Task OpenStockAsync()
    {
        ClearMessages();

        if (SelectedIngredient is null)
        {
            ErrorMessage = "Select an ingredient first.";
            return;
        }

        if (SelectedIngredientDetails is null)
        {
            ErrorMessage = "Ingredient details are not loaded yet.";
            return;
        }

        if (!SelectedIngredient.IsActive)
        {
            ErrorMessage = "Cannot open stock for an inactive ingredient.";
            return;
        }

        if (HasOpeningStock)
        {
            ErrorMessage = "Opening stock has already been recorded.";
            return;
        }

        if (OpeningStockLines.Count == 0)
        {
            ErrorMessage = "Add at least one package group.";
            return;
        }

        foreach (var line in OpeningStockLines)
        {
            if (line.Quantity <= 0 ||
                line.SelectedUnit is null ||
                !line.SelectedUnit.IsPackaging ||
                line.OriginalQuantity <= 0 ||
                line.RemainingQuantity < 0 ||
                line.RemainingQuantity > line.OriginalQuantity ||
                line.TotalValue < 0)
            {
                ErrorMessage = "Check the package group values.";
                return;
            }
        }

        IsBusy = true;

        try
        {
            var dto = new OpenStockDto
            {
                IngredientId = SelectedIngredient.Id,
                Notes = Notes,
                Lines = []
            };

            foreach (var line in OpeningStockLines)
            {
                for (var i = 0; i < line.Quantity; i++)
                {
                    dto.Lines.Add(new OpeningStockLineDto
                    {
                        IngredientUnitId = line.SelectedUnit!.IngredientUnitId,
                        OriginalQuantity = line.OriginalQuantity,
                        RemainingQuantity = line.RemainingQuantity,
                        TotalValue = line.TotalValue
                    });
                }
            }

            var result = await _inventoryService.OpenStockAsync(dto);

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Message;
                return;
            }

            var message = result.Message;

            Notes = string.Empty;
            OpeningStockLines.Clear();

            await LoadAsync();
            InventoryDataChanged?.Invoke(this, EventArgs.Empty);

            SuccessMessage = message;
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Console.WriteLine($"[Inventory] Opening stock exception: {ex}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private StockPackageDto? GetCurrentStockPackage()
    {
        var packageId = SelectedIngredientDetails?.CurrentStockPackageId;
        if (packageId is null)
            return null;

        return SelectedIngredientDetails!.Units
            .Where(unit => unit.IsPackaging)
            .SelectMany(unit => unit.Packages)
            .FirstOrDefault(package => package.Id == packageId.Value);
    }

    private async Task ContinueShortageAsync()
    {
        var action = _pendingShortageAction;
        _pendingShortageAction = null;
        ShortageWarningMessage = null;
        OnPropertyChanged(nameof(HasShortageWarning));

        if (action == "Consumption")
            await RemoveStockAsync(false, continueDespiteShortage: true);
        else if (action == "Waste")
            await RemoveStockAsync(true, continueDespiteShortage: true);
        else if (action == "AdjustmentOut")
            await AdjustAsync(false, continueDespiteShortage: true);
    }

    private void ChangeStockSource()
    {
        _pendingShortageAction = null;
        ShortageWarningMessage = null;
        OnPropertyChanged(nameof(HasShortageWarning));
        ChangeStockSourceRequested?.Invoke(this, EventArgs.Empty);
    }

    private void ClearMessages()
    {
        ErrorMessage = null;
        SuccessMessage = null;
        ShortageWarningMessage = null;
        _pendingShortageAction = null;
        OnPropertyChanged(nameof(HasShortageWarning));
    }
}
