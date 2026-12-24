using WhoOrderWhat.Shared.Ollama.Qwen3.Representations;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Orders.Representations;

namespace WhoOrderWhat.Shared.Orders.Interfaces.Services;

public interface IOrderService
{
    Task<ExtractedOrder> ExtractOrder(ExtractOrderModel model);
    Task CreateOrder(OrderModel model);
    Task<List<Order>> GetOrders();
    Task UpdateOrder(Guid id, OrderModel model);
    Task UpdateOrderStatus(Guid id, OrderStatus status);
}
