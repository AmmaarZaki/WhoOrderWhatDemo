using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.Shared.Products.Models;

namespace WhoOrderWhat.DataAccess.Products.Mappers;

public static class ProductEntityMapper
{
    public static ProductEntity ToEntity(this ProductModel model)
    {
        return new ProductEntity
        {
            Name = model.Name,
            Price = model.Price,
            Status = model.Status,
        };
    }
    
    public static ProductModel ToModel(this ProductEntity entity)
    {
        return new ProductModel
        {
            Id = entity.Id,
            Name = entity.Name,
            Price = entity.Price,
            Status = entity.Status,
        };
    }
}
