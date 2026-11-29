using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;

namespace Restaurant.BLL.Services.Interfaces;

public interface IInventoryService
{
    Task<Result> OpenStockAsync(OpenStockDto dto);
    Task<Result> PurchaseAsync(PurchaseStockDto dto);
    Task<Result> AdjustmentInAsync(AdjustStockDto dto);
    Task<Result> AdjustmentOutAsync(AdjustStockDto dto);
    Task<Result> ConsumeAsync(ConsumeIngredientDto dto);
    Task<Result> WasteAsync(WasteIngredientDto dto);
    Task<Result> PurchaseReturnAsync(PurchaseReturnDto dto);
    Task<Result<List<InventoryTransactionDto>>> GetTransactionsAsync(int ingredientId);
}
