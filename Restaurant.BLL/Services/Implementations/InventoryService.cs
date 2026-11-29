using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Entities;
using Restaurant.DAL.Repositories.Interfaces;

namespace Restaurant.BLL.Services.Implementations;

public class InventoryService : IInventoryService
{
    private readonly IUnitOfWork _unitOfWork;

    public InventoryService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }


    public async Task<Result> OpenStockAsync(OpenStockDto dto)
    {
        if (dto.IngredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (dto.Lines is null || dto.Lines.Count == 0)
            return Result.Failure("At least one opening stock line is required.");

        var notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        if (dto.Lines.Any(x => x.IngredientUnitId <= 0))
            return Result.Failure("Invalid ingredient unit ID.");

        if (dto.Lines.Any(x => x.OriginalQuantity <= 0))
            return Result.Failure("Original package quantity must be greater than zero.");

        if (dto.Lines.Any(x =>
                x.RemainingQuantity < 0 ||
                x.RemainingQuantity > x.OriginalQuantity))
        {
            return Result.Failure(
                "Remaining package quantity must be between zero and original quantity.");
        }

        if (dto.Lines.Any(x =>
                decimal.Round(x.OriginalQuantity, 6, MidpointRounding.AwayFromZero)
                != x.OriginalQuantity ||
                decimal.Round(x.RemainingQuantity, 6, MidpointRounding.AwayFromZero)
                != x.RemainingQuantity))
        {
            return Result.Failure(
                "Package quantities cannot have more than 6 decimal places.");
        }

        if (dto.Lines.Any(x => x.TotalValue < 0))
            return Result.Failure("Opening package value cannot be negative.");

        if (dto.Lines.Any(x =>
                decimal.Round(x.TotalValue, 2, MidpointRounding.AwayFromZero)
                != x.TotalValue))
        {
            return Result.Failure(
                "Opening package value cannot have more than 2 decimal places.");
        }

        var ingredient = await _unitOfWork.Inventory
            .GetForInventoryUpdateAsync(dto.IngredientId);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result.Failure("Cannot open stock for an inactive ingredient.");

        if (ingredient.StockBalance is null)
            return Result.Failure("Ingredient stock balance was not found.");

        if (await _unitOfWork.Inventory.HasOpeningStockAsync(ingredient.Id))
            return Result.Failure(
                "Opening stock has already been recorded for this ingredient.");

        var preparedLines =
            new List<(IngredientUnit Unit, long OriginalQuantity,
                long RemainingQuantity, long OriginalValue, long RemainingValue)>();

        long totalBaseQuantity = 0;
        long totalInventoryValue = 0;

        try
        {
            foreach (var line in dto.Lines)
            {
                var unit = ingredient.Units
                    .FirstOrDefault(x => x.Id == line.IngredientUnitId);

                if (unit is null)
                    return Result.Failure(
                        "A selected unit does not belong to this ingredient.");

                if (!unit.IsPackaging)
                    return Result.Failure(
                        "Opening stock packages require a packaging unit.");

                if (unit.ConversionFactor <= 0)
                    return Result.Failure(
                        "The selected packaging unit has an invalid conversion factor.");

                if (unit.StockBalance is null)
                    return Result.Failure(
                        "Stock balance for a selected unit was not found.");

                var originalPackagingQuantity = decimal.ToInt64(
                    line.OriginalQuantity * InventoryPrecision.QuantityScale);

                var remainingPackagingQuantity = decimal.ToInt64(
                    line.RemainingQuantity * InventoryPrecision.QuantityScale);

                var originalQuantity = UnitConversion.ToBaseUnits(
                    originalPackagingQuantity, unit.ConversionFactor);

                var remainingQuantity = UnitConversion.ToBaseUnits(
                    remainingPackagingQuantity, unit.ConversionFactor);

                var originalValue = decimal.ToInt64(line.TotalValue * 100m);

                if (originalQuantity <= 0)
                    return Result.Failure(
                        "Original package quantity is too small to represent.");

                var remainingValue = CalculateProportionalValue(
                    originalValue,
                    originalQuantity,
                    remainingQuantity);

                totalBaseQuantity = checked(totalBaseQuantity + remainingQuantity);
                totalInventoryValue = checked(totalInventoryValue + remainingValue);

                preparedLines.Add((
                    unit,
                    originalQuantity,
                    remainingQuantity,
                    originalValue,
                    remainingValue));
            }

            _ = checked(ingredient.StockBalance.Quantity + totalBaseQuantity);
            _ = checked(ingredient.StockBalance.InventoryValue + totalInventoryValue);

            foreach (var group in preparedLines.GroupBy(x => x.Unit.Id))
            {
                var unit = group.First().Unit;

                var totalQuantity = group.Aggregate(
                    0L, (total, line) => checked(total + line.RemainingQuantity));

                var totalValue = group.Aggregate(
                    0L, (total, line) => checked(total + line.RemainingValue));

                _ = checked(unit.StockBalance!.Quantity + totalQuantity);
                _ = checked(unit.StockBalance.InventoryValue + totalValue);
            }
        }
        catch (OverflowException)
        {
            return Result.Failure(
                "Opening stock quantity or value exceeds the supported range.");
        }

        ingredient.OpeningStockRecorded = true;

        var now = DateTime.UtcNow;

        foreach (var line in preparedLines)
        {
            // Empty packages do not represent available stock.
            if (line.RemainingQuantity == 0)
                continue;

            var transaction = new InventoryTransaction
            {
                IngredientId = ingredient.Id,
                IngredientUnitId = line.Unit.Id,
                Type = InventoryTransactionType.OpeningStock,
                UnitQuantityDelta = null,
                QuantityDelta = line.RemainingQuantity,
                ConversionFactorSnapshot = null,
                InventoryValueDelta = line.RemainingValue,
                CreatedAtUtc = now,
                Notes = notes
            };

            if (line.RemainingQuantity > 0)
            {
                var package = new StockPackage
                {
                    IngredientUnitId = line.Unit.Id,
                    CreatedFromTransaction = transaction,
                    OriginalQuantity = line.OriginalQuantity,
                    RemainingQuantity = line.RemainingQuantity,
                    OriginalValue = line.OriginalValue,
                    RemainingValue = line.RemainingValue,
                    Status = line.RemainingQuantity == line.OriginalQuantity
                        ? PackageStatus.Unopened
                        : PackageStatus.Opened,
                    CreatedAtUtc = now
                };

                transaction.CreatedPackages.Add(package);

                line.Unit.StockBalance!.Quantity += line.RemainingQuantity;
                line.Unit.StockBalance.InventoryValue += line.RemainingValue;
                line.Unit.StockBalance.UpdatedAtUtc = now;
            }

            _unitOfWork.Inventory.AddTransaction(transaction);
        }

        ingredient.StockBalance.Quantity += totalBaseQuantity;
        ingredient.StockBalance.InventoryValue += totalInventoryValue;
        ingredient.StockBalance.UpdatedAtUtc = now;

        await _unitOfWork.SaveChangesAsync();

        return Result.Success("Opening stock recorded successfully.");
    }


    public async Task<Result> PurchaseAsync(PurchaseStockDto dto)
    {
        if (dto.IngredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (dto.Lines is null || dto.Lines.Count == 0)
            return Result.Failure("At least one purchase line is required.");

        var notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();

        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        if (dto.Lines.Any(x => x.IngredientUnitId <= 0))
            return Result.Failure("Invalid ingredient unit ID.");

        if (dto.Lines.Any(x => x.PackageCount <= 0))
            return Result.Failure("Package count must be greater than zero.");

        if (dto.Lines.Any(x => x.TotalValue < 0))
            return Result.Failure("Purchase value cannot be negative.");

        if (dto.Lines.Any(x =>
                decimal.Round(x.TotalValue, 2, MidpointRounding.AwayFromZero)
                != x.TotalValue))
        {
            return Result.Failure(
                "Purchase value cannot have more than 2 decimal places.");
        }

        var ingredient = await _unitOfWork.Inventory
            .GetForInventoryUpdateAsync(dto.IngredientId);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result.Failure("Cannot purchase stock for an inactive ingredient.");

        if (ingredient.StockBalance is null)
            return Result.Failure("Ingredient stock balance was not found.");

        var preparedLines =
            new List<(IngredientUnit Unit, int PackageCount,
                long PackageQuantity, long TotalQuantity, long TotalValue)>();

        long totalBaseQuantity = 0;
        long totalInventoryValue = 0;

        try
        {
            foreach (var line in dto.Lines)
            {
                var unit = ingredient.Units
                    .FirstOrDefault(x => x.Id == line.IngredientUnitId);

                if (unit is null)
                    return Result.Failure(
                        "A selected unit does not belong to this ingredient.");

                if (!unit.IsPackaging)
                    return Result.Failure(
                        "Purchases that create packages require a packaging unit.");

                if (unit.ConversionFactor <= 0)
                    return Result.Failure(
                        "The selected packaging unit has an invalid conversion factor.");

                if (unit.StockBalance is null)
                    return Result.Failure(
                        "Stock balance for a selected unit was not found.");

                // One selected packaging unit represents exactly its configured
                // conversion factor in scaled base units.
                var packageQuantity = UnitConversion.ToBaseUnits(
                    InventoryPrecision.QuantityScale,
                    unit.ConversionFactor);

                var totalQuantity = checked(packageQuantity * line.PackageCount);
                var totalValue = decimal.ToInt64(line.TotalValue * 100m);

                if (packageQuantity <= 0 || totalQuantity <= 0)
                    return Result.Failure(
                        "Package quantity is too small to represent.");

                totalBaseQuantity = checked(totalBaseQuantity + totalQuantity);
                totalInventoryValue = checked(totalInventoryValue + totalValue);

                preparedLines.Add((
                    unit,
                    line.PackageCount,
                    packageQuantity,
                    totalQuantity,
                    totalValue));
            }

            _ = checked(ingredient.StockBalance.Quantity + totalBaseQuantity);
            _ = checked(ingredient.StockBalance.InventoryValue + totalInventoryValue);

            foreach (var group in preparedLines.GroupBy(x => x.Unit.Id))
            {
                var unit = group.First().Unit;

                var totalQuantity = group.Aggregate(
                    0L, (total, line) => checked(total + line.TotalQuantity));

                var totalValue = group.Aggregate(
                    0L, (total, line) => checked(total + line.TotalValue));

                _ = checked(unit.StockBalance!.Quantity + totalQuantity);
                _ = checked(unit.StockBalance.InventoryValue + totalValue);
            }
        }
        catch (OverflowException)
        {
            return Result.Failure(
                "Purchase quantity or value exceeds the supported range.");
        }

        var now = DateTime.UtcNow;

        foreach (var line in preparedLines)
        {
            var valuePerPackage = line.TotalValue / line.PackageCount;
            var remainder = line.TotalValue % line.PackageCount;

            var transaction = new InventoryTransaction
            {
                IngredientId = ingredient.Id,
                IngredientUnitId = line.Unit.Id,
                Type = InventoryTransactionType.Purchase,
                UnitQuantityDelta = null,
                QuantityDelta = line.TotalQuantity,
                ConversionFactorSnapshot = null,
                InventoryValueDelta = line.TotalValue,
                CreatedAtUtc = now,
                Notes = notes
            };

            for (var i = 0; i < line.PackageCount; i++)
            {
                var packageValue = valuePerPackage + (i < remainder ? 1 : 0);

                var package = new StockPackage
                {
                    IngredientUnitId = line.Unit.Id,
                    CreatedFromTransaction = transaction,
                    OriginalQuantity = line.PackageQuantity,
                    RemainingQuantity = line.PackageQuantity,
                    OriginalValue = packageValue,
                    RemainingValue = packageValue,
                    Status = PackageStatus.Unopened,
                    CreatedAtUtc = now
                };

                transaction.CreatedPackages.Add(package);
            }

            line.Unit.StockBalance!.Quantity += line.TotalQuantity;
            line.Unit.StockBalance.InventoryValue += line.TotalValue;
            line.Unit.StockBalance.UpdatedAtUtc = now;

            _unitOfWork.Inventory.AddTransaction(transaction);
        }

        ingredient.StockBalance.Quantity += totalBaseQuantity;
        ingredient.StockBalance.InventoryValue += totalInventoryValue;
        ingredient.StockBalance.UpdatedAtUtc = now;

        await _unitOfWork.SaveChangesAsync();

        return Result.Success("Stock purchased successfully.");
    }

    public Task<Result> AdjustmentInAsync(AdjustStockDto dto)
    {
        return AdjustStockAsync(dto, InventoryTransactionType.AdjustmentIn);
    }

    public Task<Result> AdjustmentOutAsync(AdjustStockDto dto)
    {
        return AdjustStockAsync(dto, InventoryTransactionType.AdjustmentOut);
    }

    private async Task<Result> AdjustStockAsync(
        AdjustStockDto dto,
        InventoryTransactionType transactionType)
    {
        if (dto.IngredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (dto.Lines is null || dto.Lines.Count == 0)
            return Result.Failure("At least one adjustment line is required.");

        if (dto.Lines.Any(x => x.IngredientUnitId <= 0 || x.Quantity <= 0))
            return Result.Failure("Every adjustment line requires a valid unit and positive quantity.");

        if (dto.Lines.Any(x =>
                decimal.Round(x.Quantity, 6, MidpointRounding.AwayFromZero) != x.Quantity))
            return Result.Failure("Adjustment quantity cannot have more than 6 decimal places.");

        if (dto.Lines.GroupBy(x => x.IngredientUnitId).Any(x => x.Count() > 1))
            return Result.Failure("Each ingredient unit can appear only once.");

        if (transactionType == InventoryTransactionType.AdjustmentIn &&
            dto.Lines.Any(x => x.ManualValue < 0 ||
                decimal.Round(x.ManualValue, 2, MidpointRounding.AwayFromZero) != x.ManualValue))
            return Result.Failure("Adjustment-in value must be non-negative and have at most 2 decimal places.");

        var notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        var ingredient = await _unitOfWork.Inventory.GetForInventoryUpdateAsync(dto.IngredientId);
        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");
        if (!ingredient.IsActive)
            return Result.Failure("Cannot adjust stock for an inactive ingredient.");
        if (ingredient.StockBalance is null)
            return Result.Failure("Ingredient stock balance was not found.");

        var package = ingredient.CurrentStockPackage;
        if (package is null || package.Id != ingredient.CurrentStockPackageId)
            return Result.Failure("Select a Current Stock Source before adjusting stock.");

        if (package.Status == PackageStatus.Returned)
            return Result.Failure("The current stock source was returned. Select another package.");

        var packageUnit = ingredient.Units.FirstOrDefault(x =>
            x.Id == package.IngredientUnitId && x.IsPackaging);
        if (packageUnit?.StockBalance is null)
            return Result.Failure("The current stock package has no valid packaging-unit balance.");

        var prepared = new List<(IngredientUnit Unit, long BaseQuantity, long UnitQuantity, long ConversionFactor, long Value)>();
        try
        {
            foreach (var line in dto.Lines)
            {
                var unit = ingredient.Units.FirstOrDefault(x => x.Id == line.IngredientUnitId);
                if (unit is null)
                    return Result.Failure("A selected unit does not belong to this ingredient.");
                if (unit.IsPackaging)
                    return Result.Failure("Enter adjustment quantities in a measurement unit, not a package unit.");

                var unitQuantity = decimal.ToInt64(line.Quantity * InventoryPrecision.QuantityScale);
                var baseQuantity = UnitConversion.ToBaseUnits(unitQuantity, unit.ConversionFactor);
                if (baseQuantity <= 0)
                    return Result.Failure("Adjustment quantity is too small to represent in the base unit.");

                var value = transactionType == InventoryTransactionType.AdjustmentIn
                    ? decimal.ToInt64(line.ManualValue * 100m)
                    : 0L;
                prepared.Add((unit, baseQuantity, unitQuantity, unit.ConversionFactor, value));
            }

            var totalQuantity = prepared.Aggregate(0L, (sum, x) => checked(sum + x.BaseQuantity));
            var totalValueIn = prepared.Aggregate(0L, (sum, x) => checked(sum + x.Value));
            var direction = transactionType == InventoryTransactionType.AdjustmentIn ? 1L : -1L;
            _ = checked(package.RemainingQuantity + direction * totalQuantity);
            _ = checked(packageUnit.StockBalance.Quantity + direction * totalQuantity);
            _ = checked(ingredient.StockBalance.Quantity + direction * totalQuantity);
            _ = checked(package.RemainingValue + totalValueIn);
            _ = checked(packageUnit.StockBalance.InventoryValue + totalValueIn);
            _ = checked(ingredient.StockBalance.InventoryValue + totalValueIn);

            if (transactionType == InventoryTransactionType.AdjustmentOut)
            {
                var runningQuantity = package.RemainingQuantity;
                var runningValue = package.RemainingValue;
                foreach (var line in prepared)
                {
                    var positiveQuantity = Math.Max(0L, runningQuantity);
                    var valuedQuantity = Math.Min(positiveQuantity, line.BaseQuantity);
                    var value = CalculateRemovalValue(runningValue, positiveQuantity, valuedQuantity);
                    runningQuantity = checked(runningQuantity - line.BaseQuantity);
                    runningValue = checked(runningValue - value);
                }
            }
        }
        catch (OverflowException)
        {
            return Result.Failure("Adjustment quantity or value exceeds the supported range.");
        }

        var now = DateTime.UtcNow;
        long quantityDelta = 0;
        long valueDelta = 0;
        var runningPackageQuantity = package.RemainingQuantity;
        var runningPackageValue = package.RemainingValue;

        foreach (var line in prepared)
        {
            var sign = transactionType == InventoryTransactionType.AdjustmentIn ? 1L : -1L;
            var lineQuantityDelta = checked(line.BaseQuantity * sign);
            var lineValueDelta = line.Value;

            if (transactionType == InventoryTransactionType.AdjustmentOut)
            {
                var positiveQuantity = Math.Max(0L, runningPackageQuantity);
                var valuedQuantity = Math.Min(positiveQuantity, line.BaseQuantity);
                lineValueDelta = -CalculateRemovalValue(
                    runningPackageValue, positiveQuantity, valuedQuantity);
            }

            runningPackageQuantity = checked(runningPackageQuantity + lineQuantityDelta);
            runningPackageValue = checked(runningPackageValue + lineValueDelta);
            quantityDelta = checked(quantityDelta + lineQuantityDelta);
            valueDelta = checked(valueDelta + lineValueDelta);

            var transaction = new InventoryTransaction
            {
                IngredientId = ingredient.Id,
                IngredientUnitId = line.Unit.Id,
                Type = transactionType,
                UnitQuantityDelta = checked(line.UnitQuantity * sign),
                QuantityDelta = lineQuantityDelta,
                ConversionFactorSnapshot = line.ConversionFactor,
                InventoryValueDelta = lineValueDelta,
                CreatedAtUtc = now,
                Notes = notes
            };
            transaction.PackageMovements.Add(new InventoryTransactionPackage
            {
                StockPackage = package,
                QuantityDelta = lineQuantityDelta,
                InventoryValueDelta = lineValueDelta
            });
            _unitOfWork.Inventory.AddTransaction(transaction);
        }

        package.RemainingQuantity = runningPackageQuantity;
        package.RemainingValue = runningPackageValue;
        package.Status = package.RemainingQuantity == 0
            ? PackageStatus.Empty
            : PackageStatus.Opened;

        packageUnit.StockBalance.Quantity = checked(packageUnit.StockBalance.Quantity + quantityDelta);
        packageUnit.StockBalance.InventoryValue = checked(packageUnit.StockBalance.InventoryValue + valueDelta);
        packageUnit.StockBalance.UpdatedAtUtc = now;

        ingredient.StockBalance.Quantity = checked(ingredient.StockBalance.Quantity + quantityDelta);
        ingredient.StockBalance.InventoryValue = checked(ingredient.StockBalance.InventoryValue + valueDelta);
        ingredient.StockBalance.UpdatedAtUtc = now;

        await _unitOfWork.SaveChangesAsync();

        return Result.Success(transactionType == InventoryTransactionType.AdjustmentIn
            ? "Stock increased on the current package successfully."
            : "Stock decreased from the current package successfully.");
    }

    public Task<Result> ConsumeAsync(ConsumeIngredientDto dto)
    {
        return RemoveStockAsync(
            dto.IngredientId,
            dto.IngredientUnitId,
            dto.BaseQuantity,
            dto.Notes,
            InventoryTransactionType.Consumption,
            "consumption",
            dto.OrderLineId);
    }

    public Task<Result> WasteAsync(WasteIngredientDto dto)
    {
        return RemoveStockAsync(
            dto.IngredientId,
            dto.IngredientUnitId,
            dto.BaseQuantity,
            dto.Notes,
            InventoryTransactionType.Waste,
            "waste");
    }

    private async Task<Result> RemoveStockAsync(
        int ingredientId,
        int ingredientUnitId,
        decimal baseQuantity,
        string? operationNotes,
        InventoryTransactionType transactionType,
        string operationName,
        long? orderLineId = null)
    {
        if (ingredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");
        if (ingredientUnitId <= 0)
            return Result.Failure("Invalid ingredient unit ID.");
        if (baseQuantity <= 0)
            return Result.Failure($"{operationName} quantity must be greater than zero.");
        if (decimal.Round(baseQuantity, 6, MidpointRounding.AwayFromZero) != baseQuantity)
            return Result.Failure($"{operationName} quantity cannot have more than 6 decimal places.");

        var notes = string.IsNullOrWhiteSpace(operationNotes) ? null : operationNotes.Trim();
        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        long scaledBaseQuantity;
        try
        {
            scaledBaseQuantity = decimal.ToInt64(baseQuantity * InventoryPrecision.QuantityScale);
        }
        catch (OverflowException)
        {
            return Result.Failure($"{operationName} quantity is too large.");
        }

        if (orderLineId.HasValue)
        {
            if (orderLineId.Value <= 0)
                return Result.Failure("Invalid order line id.");
            if (await _unitOfWork.Inventory.HasOrderLineConsumptionAsync(orderLineId.Value, ingredientId))
                return Result.Success("This order line ingredient was already consumed.");
        }

        var ingredient = await _unitOfWork.Inventory.GetForInventoryUpdateAsync(ingredientId);
        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");
        if (!ingredient.IsActive)
            return Result.Failure($"Cannot record {operationName} for an inactive ingredient.");
        if (ingredient.StockBalance is null)
            return Result.Failure("Ingredient stock balance was not found.");

        var inputUnit = ingredient.Units.FirstOrDefault(x => x.Id == ingredientUnitId);
        if (inputUnit is null)
            return Result.Failure("The selected unit does not belong to this ingredient.");
        if (inputUnit.IsPackaging)
            return Result.Failure("Enter quantities in a measurement unit. The Current Stock Source selects the physical package.");

        var package = ingredient.CurrentStockPackage;
        if (package is null || package.Id != ingredient.CurrentStockPackageId)
            return Result.Failure("Select a Current Stock Source before recording stock removal.");
        if (package.Status == PackageStatus.Returned)
            return Result.Failure("The current stock source was returned. Select another package.");

        var packageUnit = ingredient.Units.FirstOrDefault(x =>
            x.Id == package.IngredientUnitId && x.IsPackaging);
        if (packageUnit?.StockBalance is null)
            return Result.Failure("The current stock package has no valid packaging-unit balance.");

        long? unitQuantityDelta;
        try
        {
            unitQuantityDelta = inputUnit.IsPackaging
                ? null
                : -UnitConversion.FromBaseUnits(
                    scaledBaseQuantity, inputUnit.ConversionFactor);
            _ = checked(package.RemainingQuantity - scaledBaseQuantity);
            _ = checked(packageUnit.StockBalance.Quantity - scaledBaseQuantity);
            _ = checked(ingredient.StockBalance.Quantity - scaledBaseQuantity);
        }
        catch (OverflowException)
        {
            return Result.Failure($"The requested {operationName} exceeds the supported quantity range.");
        }

        var positivePackageQuantity = Math.Max(0L, package.RemainingQuantity);
        var valuedQuantity = Math.Min(positivePackageQuantity, scaledBaseQuantity);
        var removalValue = CalculateRemovalValue(
            package.RemainingValue, positivePackageQuantity, valuedQuantity);

        long newPackageValue;
        long newUnitInventoryValue;
        long newInventoryValue;
        try
        {
            newPackageValue = checked(package.RemainingValue - removalValue);
            newUnitInventoryValue = checked(packageUnit.StockBalance.InventoryValue - removalValue);
            newInventoryValue = checked(ingredient.StockBalance.InventoryValue - removalValue);
            _ = checked(packageUnit.StockBalance.Quantity - scaledBaseQuantity);
            _ = checked(ingredient.StockBalance.Quantity - scaledBaseQuantity);
        }
        catch (OverflowException)
        {
            return Result.Failure("The inventory value exceeds the supported range.");
        }

        var now = DateTime.UtcNow;
        var transaction = new InventoryTransaction
        {
            IngredientId = ingredient.Id,
            IngredientUnitId = inputUnit.Id,
            OrderLineId = orderLineId,
            Type = transactionType,
            UnitQuantityDelta = unitQuantityDelta,
            QuantityDelta = -scaledBaseQuantity,
            ConversionFactorSnapshot = inputUnit.IsPackaging
                ? null
                : inputUnit.ConversionFactor,
            InventoryValueDelta = -removalValue,
            CreatedAtUtc = now,
            Notes = notes
        };
        transaction.PackageMovements.Add(new InventoryTransactionPackage
        {
            StockPackage = package,
            QuantityDelta = -scaledBaseQuantity,
            InventoryValueDelta = -removalValue
        });

        package.RemainingQuantity = checked(package.RemainingQuantity - scaledBaseQuantity);
        package.RemainingValue = newPackageValue;
        package.Status = package.RemainingQuantity == 0
            ? PackageStatus.Empty
            : PackageStatus.Opened;

        packageUnit.StockBalance.Quantity = checked(packageUnit.StockBalance.Quantity - scaledBaseQuantity);
        packageUnit.StockBalance.InventoryValue = newUnitInventoryValue;
        packageUnit.StockBalance.UpdatedAtUtc = now;

        ingredient.StockBalance.Quantity = checked(ingredient.StockBalance.Quantity - scaledBaseQuantity);
        ingredient.StockBalance.InventoryValue = newInventoryValue;
        ingredient.StockBalance.UpdatedAtUtc = now;

        _unitOfWork.Inventory.AddTransaction(transaction);
        await _unitOfWork.SaveChangesAsync();

        return Result.Success(
            $"Ingredient {operationName} recorded on the current package successfully.");
    }

    private static long CalculateProportionalValue(
        long originalValue,
        long originalQuantity,
        long remainingQuantity)
    {
        if (originalValue <= 0 || remainingQuantity <= 0)
            return 0;

        if (remainingQuantity >= originalQuantity)
            return originalValue;

        var numerator = (Int128)originalValue * remainingQuantity;
        var quotient = numerator / originalQuantity;
        var remainder = numerator % originalQuantity;

        if (remainder * 2 >= originalQuantity)
            quotient++;

        return (long)quotient;
    }

    private static long CalculateRemovalValue(
        long inventoryValue,
        long stockQuantity,
        long consumedQuantity)
    {
        if (inventoryValue <= 0 || stockQuantity <= 0)
            return 0;

        if (consumedQuantity >= stockQuantity)
            return inventoryValue;

        var numerator = (Int128)inventoryValue * consumedQuantity;
        var quotient = numerator / stockQuantity;
        var remainder = numerator % stockQuantity;

        if (remainder * 2 >= stockQuantity)
            quotient++;

        return (long)quotient;
    }

    public async Task<Result<List<InventoryTransactionDto>>> GetTransactionsAsync(
        int ingredientId)
    {
        if (ingredientId <= 0)
            return Result<List<InventoryTransactionDto>>.Failure("Invalid ingredient ID.");

        var transactions = await _unitOfWork.Inventory.GetTransactionsAsync(ingredientId);
        var result = transactions.Select(transaction => new InventoryTransactionDto
        {
            Id = transaction.Id,
            Type = transaction.Type,
            UnitName = transaction.IngredientUnit?.Unit.Name ?? "Base unit",
            BaseUnitSymbol = transaction.Ingredient.BaseUnit.Symbol,
            UnitQuantityDelta = transaction.UnitQuantityDelta is null
                ? null
                : transaction.UnitQuantityDelta.Value / (decimal)InventoryPrecision.QuantityScale,
            BaseQuantityDelta = transaction.QuantityDelta
                / (decimal)InventoryPrecision.QuantityScale,
            InventoryValueDelta = transaction.InventoryValueDelta / 100m,
            CreatedAtUtc = transaction.CreatedAtUtc,
            Notes = transaction.Notes,
            StockPackageIds = transaction.PackageMovements
                .Select(movement => movement.StockPackageId)
                .ToList()
        }).ToList();

        return Result<List<InventoryTransactionDto>>.Success(result);
    }

    public async Task<Result> PurchaseReturnAsync(PurchaseReturnDto dto)
    {
        if (dto.IngredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (dto.StockPackageId <= 0)
            return Result.Failure("Invalid stock package ID.");

        var notes = string.IsNullOrWhiteSpace(dto.Notes)
            ? null
            : dto.Notes.Trim();

        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        var ingredient = await _unitOfWork.Inventory
            .GetForInventoryUpdateAsync(dto.IngredientId);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result.Failure(
                "Cannot return stock for an inactive ingredient.");

        if (ingredient.StockBalance is null)
            return Result.Failure(
                "Ingredient stock balance was not found.");

        var package = ingredient.Units
            .SelectMany(x => x.Packages)
            .FirstOrDefault(x => x.Id == dto.StockPackageId);

        if (package is null)
            return Result.Failure(
                "Stock package was not found for this ingredient.");

        var unit = ingredient.Units
            .First(x => x.Id == package.IngredientUnitId);

        if (!unit.IsPackaging)
            return Result.Failure(
                "Only packages belonging to packaging units can be returned.");

        if (unit.StockBalance is null)
            return Result.Failure(
                "Stock balance for the package unit was not found.");

        if (ingredient.CurrentStockPackageId == package.Id)
            return Result.Failure(
                "The current stock source cannot be returned. Select another package first.");

        if (package.Status is not (
                PackageStatus.Unopened or PackageStatus.Opened)
            || package.RemainingQuantity <= 0)
        {
            return Result.Failure(
                "This package has no remaining stock to return.");
        }

        if (package.RemainingValue < 0)
            return Result.Failure(
                "The package has an invalid remaining inventory value.");

        // The exact remaining package value must be available in both balances.
        if (unit.StockBalance.InventoryValue < package.RemainingValue
            || ingredient.StockBalance.InventoryValue < package.RemainingValue)
        {
            return Result.Failure(
                "The package remaining value exceeds the available inventory value.");
        }

        long newUnitQuantity;
        long newAggregateQuantity;
        long newUnitInventoryValue;
        long newAggregateInventoryValue;

        try
        {
            newUnitQuantity = checked(
                unit.StockBalance.Quantity - package.RemainingQuantity);

            newAggregateQuantity = checked(
                ingredient.StockBalance.Quantity - package.RemainingQuantity);

            newUnitInventoryValue = checked(
                unit.StockBalance.InventoryValue - package.RemainingValue);

            newAggregateInventoryValue = checked(
                ingredient.StockBalance.InventoryValue - package.RemainingValue);
        }
        catch (OverflowException)
        {
            return Result.Failure(
                "Purchase return exceeds the supported stock range.");
        }

        var now = DateTime.UtcNow;

        var returnedQuantity = package.RemainingQuantity;
        var returnedValue = package.RemainingValue;

        var transaction = new InventoryTransaction
        {
            IngredientId = ingredient.Id,
            IngredientUnitId = unit.Id,
            Type = InventoryTransactionType.PurchaseReturn,
            UnitQuantityDelta = null,
            QuantityDelta = -returnedQuantity,
            ConversionFactorSnapshot = null,
            InventoryValueDelta = -returnedValue,
            CreatedAtUtc = now,
            Notes = notes
        };

        transaction.PackageMovements.Add(
            new InventoryTransactionPackage
            {
                StockPackage = package,
                QuantityDelta = -returnedQuantity,
                InventoryValueDelta = -returnedValue
            });

        // Preserve the package history; remove only its remaining stock.
        package.RemainingQuantity = 0;
        package.RemainingValue = 0;
        package.Status = PackageStatus.Returned;

        unit.StockBalance.Quantity = newUnitQuantity;
        unit.StockBalance.InventoryValue = newUnitInventoryValue;
        unit.StockBalance.UpdatedAtUtc = now;

        ingredient.StockBalance.Quantity = newAggregateQuantity;
        ingredient.StockBalance.InventoryValue = newAggregateInventoryValue;
        ingredient.StockBalance.UpdatedAtUtc = now;

        _unitOfWork.Inventory.AddTransaction(transaction);

        await _unitOfWork.SaveChangesAsync();

        return Result.Success("Purchase return recorded successfully.");
    }
}
