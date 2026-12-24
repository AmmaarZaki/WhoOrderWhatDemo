using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.Shared.Products.Models;

namespace WhoOrderWhat.DataAccess.Products.Mappers;

public static class ProductOrderEntityMapper
{
    public static ProductOrderEntity ToEntity(this ProductOrderModel model)
    {
        return new ProductOrderEntity
        {
            ProductId = model.Id,
            Quantity = model.Quantity,
            PriceAtOrderCreation = model.PriceAtOrderCreation,
            DeliveryDate = model.DeliveryDate
        };
    }
    
    public static ProductOrderModel ToModel(this ProductOrderEntity entity)
    {
        return new ProductOrderModel
        {
            Id = entity.ProductId,
            Name = entity.Product.Name,
            Price = entity.Product.Price,
            Status = entity.Product.Status,
            Quantity = entity.Quantity,
            PriceAtOrderCreation = entity.PriceAtOrderCreation,
            DeliveryDate = entity.DeliveryDate
        };
    }
}
