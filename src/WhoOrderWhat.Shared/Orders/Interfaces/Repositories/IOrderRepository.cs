using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Models;

namespace WhoOrderWhat.Shared.Orders.Interfaces.Repositories;

public interface IOrderRepository
{
    Task CreateOrder(OrderModel model);
    Task<OrderModel> GetOrder(Guid id);
    Task<List<OrderModel>> GetOrders();
    Task UpdateOrder(Guid id, OrderModel model);
    Task UpdateOrderStatus(Guid id, OrderStatus status);
}
