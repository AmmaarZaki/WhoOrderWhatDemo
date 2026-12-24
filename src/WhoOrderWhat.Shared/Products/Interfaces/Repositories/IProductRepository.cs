using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Models;

namespace WhoOrderWhat.Shared.Products.Interfaces.Repositories;

public interface IProductRepository
{
    Task<Guid> CreateProduct(ProductModel product);
    Task<bool> ProductExists(Guid id);
    Task<List<ProductModel>> GetProducts();
    Task<ProductModel> GetProduct(Guid id);
    Task UpdateProduct(Guid id, ProductModel model);
    Task UpdateProductStatus(Guid id, ProductStatus status);
}
