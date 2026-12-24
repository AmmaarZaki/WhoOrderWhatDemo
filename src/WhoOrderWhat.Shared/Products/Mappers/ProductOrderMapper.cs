using WhoOrderWhat.Shared.Time;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Products.Representation;
using WhoOrderWhat.Shared.Products.Requests;

namespace WhoOrderWhat.Shared.Products.Mappers;

public static class ProductOrderMapper
{
    public static ProductOrderModel ToModel(this ProductOrderRequest request)
    {
        return new ProductOrderModel
        {
            Id = request.Id,
            Name = request.Name,
            Price = request.Price,
            Status = request.Status,
            
            Quantity = request.Quantity,
            PriceAtOrderCreation = request.Price,
            DeliveryDate = request.DeliveryDate.AsUtc()
        };
    }
    
    public static ProductOrder ToRepresentation(this ProductOrderModel model)
    {
        return new ProductOrder
        {
            Id = model.Id,
            Name = model.Name,
            Price = model.Price,
            Status = model.Status,
            
            Quantity = model.Quantity,
            PriceAtOrderCreation = model.PriceAtOrderCreation,
            DeliveryDate = model.DeliveryDate
        };
    }
}
