using WhoOrderWhat.DataAccess.Customers.Mappers;
using WhoOrderWhat.DataAccess.Orders.Entities;
using WhoOrderWhat.DataAccess.Products.Mappers;
using WhoOrderWhat.DataAccess.Solutions.Mappers;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Models;

namespace WhoOrderWhat.DataAccess.Orders.Mappers;

public static class OrderEntityMapper
{
    public static OrderEntity ToEntity(this OrderModel model)
    {
        return new OrderEntity
        {
            CustomerId = model.Customer.Id,
            Number = model.Number,
            Products = model.Products.Select(x => x.ToEntity()).ToList(),
            Solutions = model.Solutions.Select(x => x.ToEntity()).ToList(),
            TotalPrice = model.TotalPrice,
            OrderDate = model.OrderDate,
            Note = model.Note,
            Status = OrderStatus.Pending
        };
    }
    
    public static OrderModel ToModel(this OrderEntity entity)
    {
        return new OrderModel
        {
            Id = entity.Id,
            Number = entity.Number,
            Customer = entity.Customer.ToModel(),
            Products = entity.Products.Select(x => x.ToModel()).ToList(),
            Solutions = entity.Solutions.Select(x => x.ToModel()).ToList(),
            TotalPrice = entity.TotalPrice,
            OrderDate = entity.OrderDate,
            Note = entity.Note,
            Status = entity.Status,
        };
    }
}
