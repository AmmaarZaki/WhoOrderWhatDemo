using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Products.Representation;
using WhoOrderWhat.Shared.Products.Requests;

namespace WhoOrderWhat.Shared.Products.Mappers;

public static class ProductMapper
{
    public static Product ToRepresentation(this ProductModel product)
    {
        return new Product
        {
            Id = product.Id,
            Name = product.Name,
            Price = product.Price,
            Status = product.Status
        };
    }
    
    public static ProductModel ToModel(this ProductRequest request)
    {
        return new ProductModel
        {
            Id = request.Id,
            Name = request.Name,
            Price = request.Price,
            Status = request.Status
        };
    }
}
