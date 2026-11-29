using Restaurant.BLL.Common;
using Restaurant.BLL.DTOs;

namespace Restaurant.BLL.Services.Interfaces;

public interface IOrderService
{
    Task<Result<IReadOnlyList<OrderDto>>> GetOrdersAsync();
    Task<Result<OrderDto>> SaveDraftAsync(SaveOrderDto dto);
    Task<Result> TransitionAsync(long orderId, string targetStatus, bool allowShortage = false);
}