using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Products.Representation;

namespace WhoOrderWhat.Shared.Products.Interfaces.Services;

public interface IProductService
{
    Task<List<Product>> GetProducts();
    Task<Product> GetProduct(Guid id);
    Task<Guid> CreateProduct(ProductModel model);
    Task UpdateProduct(Guid id, ProductModel model);
    Task UpdateProductStatus(Guid id, ProductStatus status);
    Task<bool> ProductExists(Guid id);
}
