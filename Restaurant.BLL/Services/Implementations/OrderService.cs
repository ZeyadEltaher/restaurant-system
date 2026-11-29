using Microsoft.EntityFrameworkCore;
using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;
using Restaurant.BLL.Services.Interfaces;
using Restaurant.DAL.Context;
using Restaurant.DAL.Entities;

namespace Restaurant.BLL.Services.Implementations;

public sealed class OrderService : IOrderService
{
    private readonly ApplicationDbContext _db;
    private readonly IInventoryService? _inventory;
    public OrderService(ApplicationDbContext db, IInventoryService? inventory = null) { _db = db; _inventory = inventory; }

    public async Task<Result<IReadOnlyList<OrderDto>>> GetOrdersAsync()
    {
        var orders = await _db.Orders.AsNoTracking().Include(x => x.Lines)
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync();
        var result = orders.Select(Map).ToList();
        var lineToOrder = orders.SelectMany(order => order.Lines.Select(line => new { LineId = line.Id, OrderId = order.Id }))
            .ToDictionary(x => x.LineId, x => x.OrderId);
        var lineIds = lineToOrder.Keys.ToArray();
        if (lineIds.Length > 0)
        {
            var transactions = await _db.InventoryTransactions.AsNoTracking()
                .Where(x => x.OrderLineId.HasValue && lineIds.Contains(x.OrderLineId.Value))
                .Include(x => x.Ingredient)
                .Include(x => x.PackageMovements)
                .OrderBy(x => x.CreatedAtUtc)
                .ToListAsync();
            foreach (var transaction in transactions)
            {
                var order = result.First(x => x.Id == lineToOrder[transaction.OrderLineId!.Value]);
                var trace = order.InventoryTransactions.ToList();
                trace.Add(new OrderInventoryTransactionDto
                {
                    TransactionId = transaction.Id,
                    OrderLineId = transaction.OrderLineId!.Value,
                    IngredientId = transaction.IngredientId,
                    IngredientName = transaction.Ingredient.Name,
                    QuantityDelta = transaction.QuantityDelta,
                    InventoryValueDelta = transaction.InventoryValueDelta,
                    StockPackageIds = transaction.PackageMovements.Select(x => x.StockPackageId).ToList()
                });
                order.InventoryTransactions = trace;
            }
        }
        return Result<IReadOnlyList<OrderDto>>.Success(result);
    }

    public async Task<Result<OrderDto>> SaveDraftAsync(SaveOrderDto dto)
    {
        if (dto.Type is not (1 or 2)) return Result<OrderDto>.Failure("Choose a valid order type.");
        if (dto.Notes?.Length > 1000) return Result<OrderDto>.Failure("Order notes cannot exceed 1000 characters.");
        if (dto.Lines is null || dto.Lines.Count == 0) return Result<OrderDto>.Failure("An order must contain at least one item.");
        if (dto.Lines.Any(x => x.MenuItemId <= 0 || x.Quantity <= 0)) return Result<OrderDto>.Failure("Every order line needs an active menu item and a positive whole quantity.");
        if (dto.Lines.GroupBy(x => x.MenuItemId).Any(x => x.Count() > 1)) return Result<OrderDto>.Failure("Each menu item must appear once. Combine quantities.");

        RestaurantOrder? order = null;
        if (dto.Id.HasValue)
        {
            order = await _db.Orders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == dto.Id.Value);
            if (order is null) return Result<OrderDto>.Failure("Order not found.");
            if (order.Status != OrderStatus.Draft) return Result<OrderDto>.Failure("Only draft orders can be edited.");
            var oldLineIds = order.Lines.Select(x => x.Id).ToArray();
            if (oldLineIds.Length > 0 && await _db.InventoryTransactions.AnyAsync(x => x.OrderLineId.HasValue && oldLineIds.Contains(x.OrderLineId.Value)))
                return Result<OrderDto>.Failure("This draft has partially consumed inventory and cannot be edited. Resolve the inventory issue and retry confirmation.");
        }

        var ids = dto.Lines.Select(x => x.MenuItemId).ToArray();
        var menu = await _db.MenuItems.AsNoTracking().Where(x => ids.Contains(x.Id) && x.IsActive).ToDictionaryAsync(x => x.Id);
        if (menu.Count != ids.Length) return Result<OrderDto>.Failure("One or more menu items are missing or inactive.");

        long subtotal;
        try
        {
            subtotal = dto.Lines.Aggregate(0L, (sum, line) =>
                checked(sum + checked(menu[line.MenuItemId].PriceMinorUnits * line.Quantity)));
        }
        catch (OverflowException) { return Result<OrderDto>.Failure("Order total exceeds the supported amount."); }

        if (order is null)
        {
            order = new RestaurantOrder { OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}"[..32], CreatedAtUtc = DateTime.UtcNow };
            _db.Orders.Add(order);
        }
        else _db.OrderLines.RemoveRange(order.Lines);

        order.Type = (OrderType)dto.Type;
        order.Notes = dto.Notes?.Trim();
        order.SubtotalMinorUnits = subtotal;
        order.TotalMinorUnits = subtotal;
        order.UpdatedAtUtc = DateTime.UtcNow;
        order.Lines = dto.Lines.Select(line => {
            var item = menu[line.MenuItemId];
            return new RestaurantOrderLine {
                MenuItemId = item.Id, MenuItemNameSnapshot = item.Name,
                UnitPriceMinorUnitsSnapshot = item.PriceMinorUnits,
                Quantity = line.Quantity, LineTotalMinorUnits = checked(item.PriceMinorUnits * line.Quantity)
            };
        }).ToList();

        await _db.SaveChangesAsync();
        return Result<OrderDto>.Success(Map(order));
    }

    public async Task<Result> TransitionAsync(long orderId, string targetStatus)
    {
        if (!Enum.TryParse<OrderStatus>(targetStatus, true, out var target))
            return Result.Failure("Unknown order status.");
        var order = await _db.Orders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == orderId);
        if (order is null) return Result.Failure("Order not found.");
        var allowed = order.Status switch
        {
            OrderStatus.Draft => target is OrderStatus.Confirmed or OrderStatus.Cancelled,
            OrderStatus.Confirmed => target is OrderStatus.Preparing,
            OrderStatus.Preparing => target is OrderStatus.Ready,
            OrderStatus.Ready => target is OrderStatus.Completed,
            _ => false
        };
        if (!allowed) return Result.Failure($"Cannot move an order from {order.Status} to {target}.");

        if (target == OrderStatus.Cancelled && await _db.InventoryTransactions.AnyAsync(x => x.OrderLineId.HasValue && order.Lines.Select(l => l.Id).Contains(x.OrderLineId.Value)))
            return Result.Failure("This order has already consumed some inventory and cannot be cancelled. Complete its confirmation workflow.");

        if (target == OrderStatus.Confirmed && order.InventoryConsumedAtUtc is null)
        {
            foreach (var line in order.Lines)
            {
                var recipe = await _db.Recipes.AsNoTracking()
                    .Include(x => x.Ingredients)
                    .FirstOrDefaultAsync(x => x.MenuItemId == line.MenuItemId);
                if (recipe is null)
                    return Result.Failure($"Menu item '{line.MenuItemNameSnapshot}' has no recipe. Add a recipe before confirming the order.");

                foreach (var ingredient in recipe.Ingredients.Where(x => !x.IsOptional))
                {
                    long scaledQuantity;
                    try
                    {
                        scaledQuantity = decimal.ToInt64(decimal.Round(
                            (decimal)ingredient.QuantityBaseUnits * line.Quantity / recipe.YieldServings,
                            0, MidpointRounding.AwayFromZero));
                    }
                    catch (OverflowException)
                    {
                        return Result.Failure($"Scaled recipe quantity for '{line.MenuItemNameSnapshot}' exceeds the supported range.");
                    }
                    if (scaledQuantity <= 0)
                        return Result.Failure($"Scaled recipe quantity for '{line.MenuItemNameSnapshot}' is below supported precision.");

                    if (_inventory is null) return Result.Failure("Inventory service is unavailable.");
                    var consumed = await _inventory.ConsumeAsync(new ConsumeIngredientDto
                    {
                        IngredientId = ingredient.IngredientId,
                        IngredientUnitId = ingredient.IngredientUnitId,
                        BaseQuantity = scaledQuantity / (decimal)InventoryPrecision.QuantityScale,
                        OrderLineId = line.Id,
                        Notes = $"Order {order.OrderNumber}, line {line.Id}"
                    });
                    if (!consumed.IsSuccess)
                        return Result.Failure($"Could not consume recipe for {line.MenuItemNameSnapshot}: {consumed.Message}");
                }
            }

            // InventoryService saves and clears the shared DbContext through UnitOfWork.
            order = await _db.Orders.Include(x => x.Lines).FirstAsync(x => x.Id == orderId);
            order.InventoryConsumedAtUtc = DateTime.UtcNow;
        }

        order.Status = target;
        order.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Result.Success(target == OrderStatus.Confirmed
            ? "Order confirmed and recipe ingredients consumed."
            : "Order status updated.");
    }

    private static OrderDto Map(RestaurantOrder x) => new()
    {
        Id = x.Id, OrderNumber = x.OrderNumber, Status = x.Status.ToString(), Type = x.Type.ToString(),
        Notes = x.Notes, SubtotalMinorUnits = x.SubtotalMinorUnits, TotalMinorUnits = x.TotalMinorUnits,
        CreatedAtUtc = x.CreatedAtUtc,
        Lines = x.Lines.Select(l => new OrderLineDto {
            Id = l.Id, MenuItemId = l.MenuItemId, MenuItemName = l.MenuItemNameSnapshot,
            UnitPriceMinorUnits = l.UnitPriceMinorUnitsSnapshot, Quantity = l.Quantity,
            LineTotalMinorUnits = l.LineTotalMinorUnits
        }).ToList()
    };
}