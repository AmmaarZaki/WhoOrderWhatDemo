using WhoOrderWhat.Shared.Customers.Mappers;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Orders.Representations;
using WhoOrderWhat.Shared.Orders.Request;
using WhoOrderWhat.Shared.Products.Mappers;
using WhoOrderWhat.Shared.Solutions.Mappers;

namespace WhoOrderWhat.Shared.Orders.Mappers;

public static class OrderMapper
{
    public static OrderModel ToCreateModel(this CreateOrderRequest request)
    {
        return new OrderModel
        {
            Customer = request.Customer.ToModel(),
            Products = request.Products.Select(x => x.ToModel()).ToList(),
            Solutions = request.Solutions.Select(x => x.ToModel()).ToList(),
            Note = request.Note
        };
    }
    
    public static OrderModel ToUpdateModel(this UpdateOrderRequest request)
    {
        return new OrderModel
        {
            Customer = request.Customer.ToModel(),
            Products = request.Products.Select(x => x.ToModel()).ToList(),
            Solutions = request.Solutions.Select(x => x.ToModel()).ToList(),
            Note = request.Note,
        };
    }
    
    public static Order ToRepresentation(this OrderModel model)
    {
        return new Order
        {
            Id = model.Id,
            Number = model.Number,
            Customer = model.Customer.ToRepresentation(),
            Products = model.Products.Select(x => x.ToRepresentation()).ToList(),
            Solutions = model.Solutions.Select(x => x.ToRepresentation()).ToList(),
            TotalPrice = model.TotalPrice,
            OrderDate = model.OrderDate,
            Note = model.Note,
            Status = model.Status,
        };
    }
}
