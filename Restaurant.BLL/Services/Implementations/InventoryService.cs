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

                if (unit.StockBalance is null)
                    return Result.Failure(
                        "Stock balance for a selected unit was not found.");

                var originalQuantity = decimal.ToInt64(
                    line.OriginalQuantity * InventoryPrecision.QuantityScale);

                var remainingQuantity = decimal.ToInt64(
                    line.RemainingQuantity * InventoryPrecision.QuantityScale);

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

            foreach (var line in preparedLines)
            {
                _ = checked(
                    line.Unit.StockBalance!.Quantity + line.RemainingQuantity);

                _ = checked(
                    line.Unit.StockBalance.InventoryValue + line.RemainingValue);
            }
        }
        catch (OverflowException)
        {
            return Result.Failure(
                "Opening stock quantity or value exceeds the supported range.");
        }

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

        if (dto.Lines.Any(x => x.PackageQuantity <= 0))
            return Result.Failure("Package quantity must be greater than zero.");

        if (dto.Lines.Any(x =>
                decimal.Round(x.PackageQuantity, 6, MidpointRounding.AwayFromZero)
                != x.PackageQuantity))
        {
            return Result.Failure(
                "Package quantity cannot have more than 6 decimal places.");
        }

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

                if (unit.StockBalance is null)
                    return Result.Failure(
                        "Stock balance for a selected unit was not found.");

                var packageQuantity = decimal.ToInt64(
                    line.PackageQuantity * InventoryPrecision.QuantityScale);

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

            foreach (var line in preparedLines)
            {
                _ = checked(
                    line.Unit.StockBalance!.Quantity + line.TotalQuantity);

                _ = checked(
                    line.Unit.StockBalance.InventoryValue + line.TotalValue);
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

        var notes = string.IsNullOrWhiteSpace(dto.Notes)
            ? null
            : dto.Notes.Trim();

        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        if (dto.Lines.Any(x => x.IngredientUnitId <= 0))
            return Result.Failure("Invalid ingredient unit ID.");

        if (dto.Lines.Any(x => x.Quantity <= 0))
            return Result.Failure("Adjustment quantity must be greater than zero.");

        if (dto.Lines.Any(x =>
                decimal.Round(x.Quantity, 6, MidpointRounding.AwayFromZero)
                != x.Quantity))
        {
            return Result.Failure(
                "Adjustment quantity cannot have more than 6 decimal places.");
        }

        if (dto.Lines.GroupBy(x => x.IngredientUnitId).Any(x => x.Count() > 1))
            return Result.Failure("Each ingredient unit can appear only once.");

        var ingredient = await _unitOfWork.Inventory
            .GetForInventoryUpdateAsync(dto.IngredientId);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result.Failure("Cannot adjust stock for an inactive ingredient.");

        if (ingredient.StockBalance is null)
            return Result.Failure("Ingredient stock balance was not found.");

        var direction = transactionType == InventoryTransactionType.AdjustmentIn
            ? 1L
            : -1L;

        var preparedLines =
            new List<(IngredientUnit Unit, long BaseDelta,
                long? UnitDelta, long? ConversionFactorSnapshot)>();

        long totalBaseDelta = 0;

        try
        {
            foreach (var line in dto.Lines)
            {
                var unit = ingredient.Units
                    .FirstOrDefault(x => x.Id == line.IngredientUnitId);

                if (unit is null)
                    return Result.Failure(
                        "A selected unit does not belong to this ingredient.");

                if (unit.StockBalance is null)
                    return Result.Failure(
                        "Stock balance for a selected unit was not found.");

                var enteredQuantity = decimal.ToInt64(
                    line.Quantity * InventoryPrecision.QuantityScale);

                if (enteredQuantity <= 0)
                    return Result.Failure(
                        "Adjustment quantity is too small to represent.");

                // Packaging sizes are variable, so their adjustments use Base Unit.
                var baseQuantity = unit.IsPackaging
                    ? enteredQuantity
                    : UnitConversion.ToBaseUnits(
                        enteredQuantity,
                        unit.ConversionFactor);

                if (baseQuantity <= 0)
                    return Result.Failure(
                        "Adjustment quantity is too small to represent in the base unit.");

                var baseDelta = checked(baseQuantity * direction);

                long? unitDelta = unit.IsPackaging
                    ? null
                    : checked(enteredQuantity * direction);

                long? conversionFactorSnapshot = unit.IsPackaging
                    ? null
                    : unit.ConversionFactor;

                totalBaseDelta = checked(totalBaseDelta + baseDelta);

                _ = checked(unit.StockBalance.Quantity + baseDelta);
                _ = checked(unit.StockBalance.UnassignedQuantity + baseDelta);

                preparedLines.Add((
                    unit,
                    baseDelta,
                    unitDelta,
                    conversionFactorSnapshot));
            }

            _ = checked(ingredient.StockBalance.Quantity + totalBaseDelta);
        }
        catch (OverflowException)
        {
            return Result.Failure(
                "Adjustment quantity exceeds the supported range.");
        }

        var now = DateTime.UtcNow;

        foreach (var line in preparedLines)
        {
            var balance = line.Unit.StockBalance!;

            // Adjustments are deliberately not assigned to physical packages.
            balance.Quantity += line.BaseDelta;
            balance.UnassignedQuantity += line.BaseDelta;
            balance.UpdatedAtUtc = now;

            _unitOfWork.Inventory.AddTransaction(new InventoryTransaction
            {
                IngredientId = ingredient.Id,
                IngredientUnitId = line.Unit.Id,
                Type = transactionType,
                UnitQuantityDelta = line.UnitDelta,
                QuantityDelta = line.BaseDelta,
                ConversionFactorSnapshot = line.ConversionFactorSnapshot,
                InventoryValueDelta = 0,
                CreatedAtUtc = now,
                Notes = notes
            });
        }

        ingredient.StockBalance.Quantity += totalBaseDelta;
        ingredient.StockBalance.UpdatedAtUtc = now;

        await _unitOfWork.SaveChangesAsync();

        return Result.Success(
            transactionType == InventoryTransactionType.AdjustmentIn
                ? "Stock increased successfully."
                : "Stock decreased successfully.");
    }

    public Task<Result> ConsumeAsync(ConsumeIngredientDto dto)
    {
        return RemoveStockAsync(
            dto.IngredientId,
            dto.IngredientUnitId,
            dto.BaseQuantity,
            dto.Notes,
            InventoryTransactionType.Consumption,
            "consumption");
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
        string operationName)
    {
        if (ingredientId <= 0)
            return Result.Failure("Invalid ingredient ID.");

        if (ingredientUnitId <= 0)
            return Result.Failure("Invalid ingredient unit ID.");

        if (baseQuantity <= 0)
            return Result.Failure($"{operationName} quantity must be greater than zero.");

        if (decimal.Round(
                baseQuantity,
                6,
                MidpointRounding.AwayFromZero) != baseQuantity)
        {
            return Result.Failure(
                $"{operationName} quantity cannot have more than 6 decimal places.");
        }

        var notes = string.IsNullOrWhiteSpace(operationNotes)
            ? null
            : operationNotes.Trim();

        if (notes?.Length > 500)
            return Result.Failure("Notes cannot exceed 500 characters.");

        long scaledBaseQuantity;

        try
        {
            scaledBaseQuantity = decimal.ToInt64(
                baseQuantity * InventoryPrecision.QuantityScale);
        }
        catch (OverflowException)
        {
            return Result.Failure($"{operationName} quantity is too large.");
        }

        var ingredient = await _unitOfWork.Inventory
            .GetForInventoryUpdateAsync(ingredientId);

        if (ingredient is null)
            return Result.Failure("Ingredient was not found.");

        if (!ingredient.IsActive)
            return Result.Failure(
                $"Cannot record {operationName} for an inactive ingredient.");

        var unit = ingredient.Units
            .FirstOrDefault(x => x.Id == ingredientUnitId);

        if (unit is null)
            return Result.Failure(
                "The selected unit does not belong to this ingredient.");

        if (unit.StockBalance is null)
            return Result.Failure(
                "Stock balance for the selected unit was not found.");

        if (ingredient.StockBalance is null)
            return Result.Failure(
                "Ingredient stock balance was not found.");

        long newUnitQuantity;
        long newUnassignedQuantity;
        long newBaseQuantity;
        long removalValue;
        long? unitQuantityDelta;
        long? conversionFactorSnapshot;

        var packageAllocations = new List<(StockPackage Package, long Quantity)>();

        try
        {
            newUnitQuantity = checked(
                unit.StockBalance.Quantity - scaledBaseQuantity);

            newBaseQuantity = checked(
                ingredient.StockBalance.Quantity - scaledBaseQuantity);

            removalValue = CalculateRemovalValue(
                unit.StockBalance.InventoryValue,
                unit.StockBalance.Quantity,
                scaledBaseQuantity);

            if (unit.IsPackaging)
            {
                // Opened packages first, then unopened packages.
                var packages = unit.Packages
                    .Where(x =>
                        x.RemainingQuantity > 0 &&
                        (x.Status == PackageStatus.Opened ||
                         x.Status == PackageStatus.Unopened))
                    .OrderBy(x => x.Status == PackageStatus.Opened ? 0 : 1)
                    .ThenBy(x => x.CreatedAtUtc)
                    .ThenBy(x => x.Id)
                    .ToList();

                var remainingToAllocate = scaledBaseQuantity;

                foreach (var package in packages)
                {
                    if (remainingToAllocate == 0)
                        break;

                    var allocatedQuantity = Math.Min(
                        package.RemainingQuantity,
                        remainingToAllocate);

                    packageAllocations.Add((package, allocatedQuantity));
                    remainingToAllocate -= allocatedQuantity;
                }

                // Any shortage is recorded as negative unassigned stock.
                newUnassignedQuantity = checked(
                    unit.StockBalance.UnassignedQuantity - remainingToAllocate);
            }
            else
            {
                // Measurement units do not have physical packages.
                newUnassignedQuantity = checked(
                    unit.StockBalance.UnassignedQuantity - scaledBaseQuantity);
            }

            if (unit.IsPackaging)
            {
                unitQuantityDelta = null;
                conversionFactorSnapshot = null;
            }
            else
            {
                unitQuantityDelta = -UnitConversion.FromBaseUnits(
                    scaledBaseQuantity,
                    unit.ConversionFactor);

                conversionFactorSnapshot = unit.ConversionFactor;
            }
        }
        catch (OverflowException)
        {
            return Result.Failure(
                $"The requested {operationName} exceeds the supported quantity range.");
        }

        long newUnitInventoryValue;
        long newInventoryValue;

        try
        {
            newUnitInventoryValue = checked(
                unit.StockBalance.InventoryValue - removalValue);

            newInventoryValue = checked(
                ingredient.StockBalance.InventoryValue - removalValue);
        }
        catch (OverflowException)
        {
            return Result.Failure(
                "The inventory value exceeds the supported range.");
        }

        // Allocate only the package-consumed share of the unit valuation.
        // Any remaining share belongs to UnassignedQuantity.
        var packageAllocatedQuantity = packageAllocations.Aggregate(
            Int128.Zero,
            (total, allocation) => total + allocation.Quantity);

        // Only the portion covered by the unit's positive stock carries value.
        // Packages are consumed before unassigned stock, so calculate their
        // share against covered quantity, not the full requested quantity.
        var coveredQuantity = Math.Min(
            scaledBaseQuantity,
            Math.Max(0, unit.StockBalance.Quantity));

        var packageRemovalValue = CalculateRemovalValue(
            removalValue,
            coveredQuantity,
            Math.Min((long)packageAllocatedQuantity, coveredQuantity));

        var packageValueAllocations = AllocatePackageValues(
            packageAllocations,
            packageRemovalValue);

        var transaction = new InventoryTransaction
        {
            IngredientId = ingredient.Id,
            IngredientUnitId = unit.Id,
            Type = transactionType,
            UnitQuantityDelta = unitQuantityDelta,
            QuantityDelta = -scaledBaseQuantity,
            ConversionFactorSnapshot = conversionFactorSnapshot,
            InventoryValueDelta = -removalValue,
            CreatedAtUtc = DateTime.UtcNow,
            Notes = notes
        };

        foreach (var allocation in packageAllocations)
        {
            var package = allocation.Package;
            var quantity = allocation.Quantity;
            var value = packageValueAllocations.GetValueOrDefault(package.Id);

            package.RemainingQuantity -= quantity;
            package.RemainingValue -= value;

            package.Status = package.RemainingQuantity == 0
                ? PackageStatus.Empty
                : PackageStatus.Opened;

            transaction.PackageMovements.Add(new InventoryTransactionPackage
            {
                StockPackage = package,
                QuantityDelta = -quantity,
                InventoryValueDelta = -value
            });
        }

        var now = transaction.CreatedAtUtc;

        unit.StockBalance.Quantity = newUnitQuantity;
        unit.StockBalance.UnassignedQuantity = newUnassignedQuantity;
        unit.StockBalance.InventoryValue = newUnitInventoryValue;
        unit.StockBalance.UpdatedAtUtc = now;

        ingredient.StockBalance.Quantity = newBaseQuantity;
        ingredient.StockBalance.InventoryValue = newInventoryValue;
        ingredient.StockBalance.UpdatedAtUtc = now;

        _unitOfWork.Inventory.AddTransaction(transaction);

        await _unitOfWork.SaveChangesAsync();

        return Result.Success(
            $"Ingredient {operationName} recorded successfully.");
    }

    private static Dictionary<long, long> AllocatePackageValues(
        List<(StockPackage Package, long Quantity)> allocations,
        long totalValue)
    {
        var result = new Dictionary<long, long>();

        if (totalValue <= 0 || allocations.Count == 0)
            return result;

        var totalAllocatedQuantity = allocations.Aggregate(
            Int128.Zero,
            (total, allocation) => total + allocation.Quantity);
        if (totalAllocatedQuantity <= 0)
            return result;

        long remainingValue = totalValue;

        // Proportional allocation, capped by each package's remaining value.
        for (var i = 0; i < allocations.Count; i++)
        {
            var (package, quantity) = allocations[i];

            var proposed = i == allocations.Count - 1
                ? remainingValue
                : (long)(((Int128)totalValue * quantity) / totalAllocatedQuantity);

            var allocatedValue = Math.Min(
                Math.Max(0, proposed),
                package.RemainingValue);

            if (allocatedValue > 0)
                result[package.Id] = allocatedValue;

            remainingValue -= allocatedValue;
        }

        // Redistribute any amount left because an earlier package hit its cap.
        foreach (var (package, _) in allocations)
        {
            if (remainingValue == 0)
                break;

            var alreadyAllocated = result.GetValueOrDefault(package.Id);
            var available = package.RemainingValue - alreadyAllocated;
            var extra = Math.Min(available, remainingValue);

            if (extra <= 0)
                continue;

            result[package.Id] = alreadyAllocated + extra;
            remainingValue -= extra;
        }

        return result;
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
