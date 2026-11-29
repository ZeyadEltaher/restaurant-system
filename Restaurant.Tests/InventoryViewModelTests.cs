using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.Desktop.ViewModels;

namespace Restaurant.Tests;

public class InventoryViewModelTests
{
    [Fact]
    public void TransactionSearch_ShouldFilterHistoryByNotesTypeAndPackage()
    {
        var viewModel = CreateViewModel();

        viewModel.Transactions.Add(new InventoryTransactionDto
        {
            Id = 1,
            Type = Restaurant.DAL.Entities.InventoryTransactionType.Waste,
            UnitName = "Gram",
            BaseUnitSymbol = "g",
            BaseQuantityDelta = -2,
            InventoryValueDelta = -1.5m,
            Notes = "Spilled flour",
            StockPackageIds = [100]
        });
        viewModel.Transactions.Add(new InventoryTransactionDto
        {
            Id = 2,
            Type = Restaurant.DAL.Entities.InventoryTransactionType.Purchase,
            UnitName = "Bag",
            BaseUnitSymbol = "g",
            BaseQuantityDelta = 10,
            InventoryValueDelta = 20,
            Notes = "Supplier receipt",
            StockPackageIds = [200]
        });

        viewModel.TransactionSearchText = "spilled";

        var filtered = Assert.Single(viewModel.FilteredTransactions);
        Assert.Equal(1, filtered.Id);

        viewModel.TransactionSearchText = "#200";
        Assert.Single(viewModel.FilteredTransactions);
        Assert.Equal(2, viewModel.FilteredTransactions[0].Id);

        viewModel.TransactionSearchText = string.Empty;
        Assert.Equal(2, viewModel.FilteredTransactions.Count);
    }

    [Fact]
    public void SelectingIngredient_ShouldLoadPackagingUnitsOnly()
    {
        var ingredientService = new FakeIngredientService
        {
            Details = CreateDetails(hasOpeningStock: false)
        };

        var viewModel = CreateViewModel(ingredientService);

        viewModel.SelectedIngredient = CreateIngredient();

        Assert.Single(viewModel.PackagingUnits);
        Assert.Equal(10, viewModel.PackagingUnits[0].IngredientUnitId);
        Assert.True(viewModel.PackagingUnits[0].IsPackaging);
    }

    [Fact]
    public async Task OpenStockCommand_ShouldExpandPackageGroupIntoSeparateLines()
    {
        var ingredientService = new FakeIngredientService
        {
            Details = CreateDetails(hasOpeningStock: false)
        };

        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(ingredientService, inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();

        viewModel.AddOpeningStockLineCommand.Execute(null);

        var line = Assert.Single(viewModel.OpeningStockLines);
        line.Quantity = 3;
        line.SelectedUnit = viewModel.PackagingUnits[0];
        line.OriginalQuantity = 12;
        line.RemainingQuantity = 8;
        line.TotalValue = 150;

        await viewModel.OpenStockCommand.ExecuteAsync(null);

        var submitted = Assert.IsType<OpenStockDto>(
            inventoryService.SubmittedDto);

        Assert.Equal(1, submitted.IngredientId);
        Assert.Equal(3, submitted.Lines.Count);

        Assert.All(submitted.Lines, package =>
        {
            Assert.Equal(10, package.IngredientUnitId);
            Assert.Equal(12, package.OriginalQuantity);
            Assert.Equal(8, package.RemainingQuantity);
            Assert.Equal(150, package.TotalValue);
        });

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task OpenStockCommand_ShouldPreventDuplicateOpeningStock()
    {
        var ingredientService = new FakeIngredientService
        {
            Details = CreateDetails(hasOpeningStock: true)
        };

        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(ingredientService, inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();

        viewModel.AddOpeningStockLineCommand.Execute(null);

        await viewModel.OpenStockCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedDto);
        Assert.Equal(
            "Opening stock has already been recorded.",
            viewModel.ErrorMessage);
    }

    [Fact]
    public async Task OpenStockCommand_ShouldExposeServiceFailure()
    {
        var ingredientService = new FakeIngredientService
        {
            Details = CreateDetails(hasOpeningStock: false)
        };

        var inventoryService = new FakeInventoryService
        {
            OpenStockResult = Result.Failure("Opening stock failed.")
        };

        var viewModel = CreateViewModel(ingredientService, inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddOpeningStockLineCommand.Execute(null);

        var line = Assert.Single(viewModel.OpeningStockLines);
        line.SelectedUnit = viewModel.PackagingUnits[0];
        line.OriginalQuantity = 12;
        line.RemainingQuantity = 12;
        line.TotalValue = 150;

        await viewModel.OpenStockCommand.ExecuteAsync(null);

        Assert.Equal("Opening stock failed.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Single(viewModel.OpeningStockLines);
    }

    [Fact]
    public async Task PurchaseCommand_ShouldSubmitPackageGroupCorrectly()
    {
        var ingredientService = new FakeIngredientService
        {
            Details = CreateDetails(hasOpeningStock: false)
        };

        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(ingredientService, inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddPurchaseStockLineCommand.Execute(null);

        var line = Assert.Single(viewModel.PurchaseStockLines);
        line.PackageCount = 3;
        line.SelectedUnit = viewModel.PackagingUnits[0];
        line.PackageQuantity = 12;
        line.TotalValue = 150;

        viewModel.Notes = "November purchase";

        await viewModel.PurchaseCommand.ExecuteAsync(null);

        var submitted = Assert.IsType<PurchaseStockDto>(
            inventoryService.SubmittedPurchaseDto);

        Assert.Equal(1, submitted.IngredientId);
        Assert.Equal("November purchase", submitted.Notes);

        var package = Assert.Single(submitted.Lines);
        Assert.Equal(10, package.IngredientUnitId);
        Assert.Equal(3, package.PackageCount);
        Assert.Equal(12, package.PackageQuantity);
        Assert.Equal(150, package.TotalValue);

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Empty(viewModel.PurchaseStockLines);
    }

    [Fact]
    public async Task PurchaseCommand_ShouldRejectInvalidPackageGroup()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddPurchaseStockLineCommand.Execute(null);

        var line = Assert.Single(viewModel.PurchaseStockLines);
        line.PackageCount = 2;
        line.SelectedUnit = viewModel.PackagingUnits[0];
        line.PackageQuantity = 0;
        line.TotalValue = 100;

        await viewModel.PurchaseCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedPurchaseDto);
        Assert.Equal(
            "Check the purchase package group values.",
            viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task PurchaseCommand_ShouldExposeServiceFailure()
    {
        var inventoryService = new FakeInventoryService
        {
            PurchaseResult = Result.Failure("Purchase failed.")
        };

        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddPurchaseStockLineCommand.Execute(null);

        var line = Assert.Single(viewModel.PurchaseStockLines);
        line.PackageCount = 2;
        line.SelectedUnit = viewModel.PackagingUnits[0];
        line.PackageQuantity = 12;
        line.TotalValue = 100;

        await viewModel.PurchaseCommand.ExecuteAsync(null);

        Assert.Equal("Purchase failed.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Single(viewModel.PurchaseStockLines);
    }

    [Fact]
    public void SelectingAnotherIngredient_ShouldClearPurchaseLines()
    {
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            });

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddPurchaseStockLineCommand.Execute(null);

        Assert.Single(viewModel.PurchaseStockLines);

        viewModel.SelectedIngredient = new IngredientListDto
        {
            Id = 2,
            Name = "Sugar",
            IsActive = true
        };

        Assert.Empty(viewModel.PurchaseStockLines);
    }

    [Fact]
    public async Task AdjustmentInCommand_ShouldSubmitCorrectDto()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddAdjustmentInLineCommand.Execute(null);

        var line = Assert.Single(viewModel.AdjustmentInLines);
        line.SelectedUnit = viewModel.MeasurementUnits[0];
        line.Quantity = 500;
        line.ManualValue = 75;

        viewModel.Notes = "Inventory correction";

        await viewModel.AdjustmentInCommand.ExecuteAsync(null);

        var submitted = Assert.IsType<AdjustStockDto>(
            inventoryService.SubmittedAdjustmentInDto);

        Assert.Equal(1, submitted.IngredientId);
        Assert.Equal("Inventory correction", submitted.Notes);

        var adjustment = Assert.Single(submitted.Lines);
        Assert.Equal(11, adjustment.IngredientUnitId);
        Assert.Equal(500, adjustment.Quantity);
        Assert.Equal(75, adjustment.ManualValue);

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Empty(viewModel.AdjustmentInLines);
    }

    [Fact]
    public async Task AdjustmentOutCommand_ShouldSubmitCorrectDto()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddAdjustmentOutLineCommand.Execute(null);

        var line = Assert.Single(viewModel.AdjustmentOutLines);
        line.SelectedUnit = viewModel.MeasurementUnits[0];
        line.Quantity = 250;

        viewModel.Notes = "Damaged stock correction";

        await viewModel.AdjustmentOutCommand.ExecuteAsync(null);

        var submitted = Assert.IsType<AdjustStockDto>(
            inventoryService.SubmittedAdjustmentOutDto);

        Assert.Equal(1, submitted.IngredientId);
        Assert.Equal("Damaged stock correction", submitted.Notes);

        var adjustment = Assert.Single(submitted.Lines);
        Assert.Equal(11, adjustment.IngredientUnitId);
        Assert.Equal(250, adjustment.Quantity);

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Empty(viewModel.AdjustmentOutLines);
    }

    [Fact]
    public async Task AdjustmentCommand_ShouldRejectInvalidLine()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddAdjustmentInLineCommand.Execute(null);

        var line = Assert.Single(viewModel.AdjustmentInLines);
        line.SelectedUnit = viewModel.MeasurementUnits[0];
        line.Quantity = 0;

        await viewModel.AdjustmentInCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedAdjustmentInDto);
        Assert.Equal(
            "Check the adjustment line values.",
            viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Single(viewModel.AdjustmentInLines);
    }

    [Fact]
    public async Task AdjustmentCommand_ShouldExposeServiceFailure()
    {
        var inventoryService = new FakeInventoryService
        {
            AdjustmentInResult = Result.Failure("Adjustment failed.")
        };

        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddAdjustmentInLineCommand.Execute(null);

        var line = Assert.Single(viewModel.AdjustmentInLines);
        line.SelectedUnit = viewModel.MeasurementUnits[0];
        line.Quantity = 100;

        await viewModel.AdjustmentInCommand.ExecuteAsync(null);

        Assert.Equal("Adjustment failed.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Single(viewModel.AdjustmentInLines);
    }


    [Fact]
    public async Task ConsumeCommand_ShouldConvertSelectedUnitQuantityToBaseUnits()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.ConsumeSelectedUnit = viewModel.MeasurementUnits[1];
        viewModel.ConsumeQuantity = 2;
        viewModel.Notes = "Kitchen consumption";

        await viewModel.ConsumeCommand.ExecuteAsync(null);

        var submitted = Assert.IsType<ConsumeIngredientDto>(
            inventoryService.SubmittedConsumeDto);

        Assert.Equal(1, submitted.IngredientId);
        Assert.Equal(12, submitted.IngredientUnitId);
        Assert.Equal(24, submitted.BaseQuantity);
        Assert.Equal("Kitchen consumption", submitted.Notes);

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Null(viewModel.ConsumeSelectedUnit);
        Assert.Equal(0, viewModel.ConsumeQuantity);
    }

    [Fact]
    public async Task WasteCommand_ShouldConvertSelectedUnitQuantityToBaseUnits()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.WasteSelectedUnit = viewModel.MeasurementUnits[0];
        viewModel.WasteQuantity = 250;
        viewModel.Notes = "Damaged ingredient";

        await viewModel.WasteCommand.ExecuteAsync(null);

        var submitted = Assert.IsType<WasteIngredientDto>(
            inventoryService.SubmittedWasteDto);

        Assert.Equal(1, submitted.IngredientId);
        Assert.Equal(11, submitted.IngredientUnitId);
        Assert.Equal(250, submitted.BaseQuantity);
        Assert.Equal("Damaged ingredient", submitted.Notes);

        Assert.Null(viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Null(viewModel.WasteSelectedUnit);
        Assert.Equal(0, viewModel.WasteQuantity);
    }

    [Fact]
    public async Task ConsumeCommand_ShouldRejectInvalidQuantity()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.ConsumeSelectedUnit = viewModel.MeasurementUnits[1];
        viewModel.ConsumeQuantity = 0;

        await viewModel.ConsumeCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedConsumeDto);
        Assert.Equal(
            "Check the consumption unit and quantity.",
            viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task WasteCommand_ShouldPreserveInputWhenServiceFails()
    {
        var inventoryService = new FakeInventoryService
        {
            WasteResult = Result.Failure("Waste failed.")
        };

        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.WasteSelectedUnit = viewModel.MeasurementUnits[1];
        viewModel.WasteQuantity = 3;
        viewModel.Notes = "Expired stock";

        await viewModel.WasteCommand.ExecuteAsync(null);

        Assert.Equal("Waste failed.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(3, viewModel.WasteQuantity);
        Assert.Equal(
            12,
            viewModel.WasteSelectedUnit!.IngredientUnitId);
        Assert.Equal("Expired stock", viewModel.Notes);
    }

    [Fact]
    public async Task ConsumeCommand_ShouldPreserveInputWhenServiceFails()
    {
        var inventoryService = new FakeInventoryService
        {
            ConsumeResult = Result.Failure("Consumption failed.")
        };

        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.ConsumeSelectedUnit = viewModel.MeasurementUnits[1];
        viewModel.ConsumeQuantity = 2;
        viewModel.Notes = "Kitchen use";

        await viewModel.ConsumeCommand.ExecuteAsync(null);

        Assert.Equal("Consumption failed.", viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(2, viewModel.ConsumeQuantity);
        Assert.Equal(12, viewModel.ConsumeSelectedUnit!.IngredientUnitId);
        Assert.Equal("Kitchen use", viewModel.Notes);
    }

    [Fact]
    public async Task WasteCommand_ShouldRejectInvalidQuantity()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.WasteSelectedUnit = viewModel.MeasurementUnits[1];
        viewModel.WasteQuantity = 0;

        await viewModel.WasteCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedWasteDto);
        Assert.Equal(
            "Check the waste unit and quantity.",
            viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ConsumeCommand_ShouldRejectUnitFromAnotherIngredient()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.ConsumeSelectedUnit = new IngredientUnitDto
        {
            IngredientUnitId = 999,
            ConversionFactor = 1
        };
        viewModel.ConsumeQuantity = 5;

        await viewModel.ConsumeCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedConsumeDto);
        Assert.Equal(
            "Check the consumption unit and quantity.",
            viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ConsumeCommand_ShouldRejectConvertedQuantityWithMoreThanSixDecimals()
    {
        var inventoryService = new FakeInventoryService();
        var viewModel = CreateViewModel(
            new FakeIngredientService
            {
                Details = CreateDetails(hasOpeningStock: false)
            },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.ConsumeSelectedUnit = viewModel.MeasurementUnits[1];
        viewModel.ConsumeQuantity = 0.0000001m;

        await viewModel.ConsumeCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedConsumeDto);
        Assert.Equal(
            "The converted quantity must have at most 6 decimal places.",
            viewModel.ErrorMessage);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task WasteCommand_ShouldRequireConfirmationBeforeNegativeBalance()
    {
        var inventoryService = new FakeInventoryService();
        var details = CreateDetails(hasOpeningStock: true);
        details.Units[0].Packages[0].RemainingQuantity = 1_000_000;

        var viewModel = CreateViewModel(
            new FakeIngredientService { Details = details },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.WasteSelectedUnit = viewModel.MeasurementUnits[0];
        viewModel.WasteQuantity = 2m;

        await viewModel.WasteCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedWasteDto);
        Assert.True(viewModel.HasShortageWarning);

        await viewModel.ContinueShortageCommand.ExecuteAsync(null);

        Assert.NotNull(inventoryService.SubmittedWasteDto);
        Assert.False(viewModel.HasShortageWarning);
    }

    [Fact]
    public async Task AdjustmentOutCommand_ShouldRequireConfirmationBeforeNegativeBalance()
    {
        var inventoryService = new FakeInventoryService();
        var details = CreateDetails(hasOpeningStock: true);
        details.Units[0].Packages[0].RemainingQuantity = 1_000_000;

        var viewModel = CreateViewModel(
            new FakeIngredientService { Details = details },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.AddAdjustmentOutLineCommand.Execute(null);
        var line = Assert.Single(viewModel.AdjustmentOutLines);
        line.SelectedUnit = viewModel.MeasurementUnits[0];
        line.Quantity = 2m;

        await viewModel.AdjustmentOutCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedAdjustmentOutDto);
        Assert.True(viewModel.HasShortageWarning);

        await viewModel.ContinueShortageCommand.ExecuteAsync(null);

        Assert.NotNull(inventoryService.SubmittedAdjustmentOutDto);
        Assert.False(viewModel.HasShortageWarning);
    }

    [Fact]
    public async Task ConsumeCommand_ShouldRequireConfirmationBeforeUsingNegativePackageBalance()
    {
        var inventoryService = new FakeInventoryService();
        var details = CreateDetails(hasOpeningStock: true);
        details.Units[0].Packages[0].RemainingQuantity = 1_000_000;

        var viewModel = CreateViewModel(
            new FakeIngredientService { Details = details },
            inventoryService);

        viewModel.SelectedIngredient = CreateIngredient();
        viewModel.ConsumeSelectedUnit = viewModel.MeasurementUnits[0];
        viewModel.ConsumeQuantity = 2m;

        await viewModel.ConsumeCommand.ExecuteAsync(null);

        Assert.Null(inventoryService.SubmittedConsumeDto);
        Assert.True(viewModel.HasShortageWarning);
        Assert.Contains("continue anyway", viewModel.ShortageWarningMessage);

        await viewModel.ContinueShortageCommand.ExecuteAsync(null);

        Assert.NotNull(inventoryService.SubmittedConsumeDto);
        Assert.False(viewModel.HasShortageWarning);
    }

    private static InventoryViewModel CreateViewModel(
        FakeIngredientService? ingredientService = null,
        FakeInventoryService? inventoryService = null)
    {
        return new InventoryViewModel(
            ingredientService ?? new FakeIngredientService(),
            inventoryService ?? new FakeInventoryService());
    }

    private static IngredientListDto CreateIngredient()
    {
        return new IngredientListDto
        {
            Id = 1,
            Name = "Flour",
            BaseUnitName = "Gram",
            BaseUnitSymbol = "g",
            IsActive = true
        };
    }

    private static IngredientDetailsDto CreateDetails(bool hasOpeningStock)
    {
        return new IngredientDetailsDto
        {
            Id = 1,
            Name = "Flour",
            BaseUnitId = 1,
            BaseUnitName = "Gram",
            BaseUnitSymbol = "g",
            IsActive = true,
            HasOpeningStock = hasOpeningStock,
            CurrentStockPackageId = 100,
            Units =
            [
                new IngredientUnitDto
                {
                    IngredientUnitId = 10,
                    UnitId = 2,
                    UnitName = "Bag",
                    UnitSymbol = "bag",
                    ConversionFactor = 12,
                    IsPackaging = true,
                    Packages =
                    [
                        new StockPackageDto
                        {
                            Id = 100,
                            IngredientUnitId = 10,
                            UnitName = "Bag",
                            UnitSymbol = "bag",
                            BaseUnitSymbol = "kg",
                            RemainingQuantity = 1_000_000_000,
                            RemainingValue = 10_000,
                            Status = Restaurant.DAL.Entities.PackageStatus.Opened
                        }
                    ]
                },
                new IngredientUnitDto
                {
                    IngredientUnitId = 11,
                    UnitId = 3,
                    UnitName = "Gram",
                    UnitSymbol = "g",
                    ConversionFactor = 1,
                    IsPackaging = false
                },
                new IngredientUnitDto
                {
                    IngredientUnitId = 12,
                    UnitId = 4,
                    UnitName = "Dozen",
                    UnitSymbol = "dz",
                    ConversionFactor = 12,
                    IsPackaging = false
                }
            ]
        };
    }

    private sealed class FakeIngredientService : IIngredientService
    {
        public IngredientDetailsDto? Details { get; set; }

        public Task<Result<int>> CreateAsync(CreateIngredientDto dto) =>
            Task.FromResult(Result<int>.Success(1));

        public Task<Result<List<IngredientListDto>>> GetAllAsync() =>
            Task.FromResult(
                Result<List<IngredientListDto>>.Success([CreateIngredient()]));

        public Task<Result<IngredientDetailsDto>> GetByIdAsync(int id) =>
            Task.FromResult(
                Details is not null && Details.Id == id
                    ? Result<IngredientDetailsDto>.Success(Details)
                    : Result<IngredientDetailsDto>.Failure("Ingredient not found."));

        public Task<Result> UpdateAsync(UpdateIngredientDto dto) =>
            Task.FromResult(Result.Success());

        public Task<Result> SetActiveAsync(int id, bool isActive) =>
            Task.FromResult(Result.Success());

        public Task<Result<SetCurrentStockPackageResultDto>>
            SetCurrentStockPackageAsync(SetCurrentStockPackageDto dto) =>
            Task.FromResult(
                Result<SetCurrentStockPackageResultDto>.Success(
                    new SetCurrentStockPackageResultDto
                    {
                        CurrentStockPackageId = dto.StockPackageId
                    }));

        public Task<Result> AddUnitAsync(AddIngredientUnitDto dto) =>
            Task.FromResult(Result.Success());
    }

    private sealed class FakeInventoryService : IInventoryService
    {
        public OpenStockDto? SubmittedDto { get; private set; }
        public PurchaseStockDto? SubmittedPurchaseDto { get; private set; }
        public AdjustStockDto? SubmittedAdjustmentInDto { get; private set; }
        public AdjustStockDto? SubmittedAdjustmentOutDto { get; private set; }
        public ConsumeIngredientDto? SubmittedConsumeDto { get; private set; }
        public WasteIngredientDto? SubmittedWasteDto { get; private set; }

        public Result ConsumeResult { get; set; } = Result.Success();
        public Result WasteResult { get; set; } = Result.Success();

        public Result OpenStockResult { get; set; } = Result.Success();
        public Result PurchaseResult { get; set; } = Result.Success();
        public Result AdjustmentInResult { get; set; } = Result.Success();
        public Result AdjustmentOutResult { get; set; } = Result.Success();

        public Task<Result> OpenStockAsync(OpenStockDto dto)
        {
            SubmittedDto = dto;
            return Task.FromResult(OpenStockResult);
        }

        public Task<Result> PurchaseAsync(PurchaseStockDto dto)
        {
            SubmittedPurchaseDto = dto;
            return Task.FromResult(PurchaseResult);
        }

        public Task<Result> AdjustmentInAsync(AdjustStockDto dto)
        {
            SubmittedAdjustmentInDto = dto;
            return Task.FromResult(AdjustmentInResult);
        }

        public Task<Result> AdjustmentOutAsync(AdjustStockDto dto)
        {
            SubmittedAdjustmentOutDto = dto;
            return Task.FromResult(AdjustmentOutResult);
        }

        public Task<Result> ConsumeAsync(ConsumeIngredientDto dto)
        {
            SubmittedConsumeDto = dto;
            return Task.FromResult(ConsumeResult);
        }

        public Task<Result> WasteAsync(WasteIngredientDto dto)
        {
            SubmittedWasteDto = dto;
            return Task.FromResult(WasteResult);
        }

        public Task<Result> PurchaseReturnAsync(PurchaseReturnDto dto) =>
            Task.FromResult(Result.Success());

        public Task<Result<List<InventoryTransactionDto>>> GetTransactionsAsync(int ingredientId) =>
            Task.FromResult(Result<List<InventoryTransactionDto>>.Success([]));
    }
}
