using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Interfaces.Repositories;
using WhoOrderWhat.Shared.Products.Interfaces.Services;
using WhoOrderWhat.Shared.Products.Mappers;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Products.Representation;

namespace WhoOrderWhat.Service.Products;

public class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;

    public ProductService(IProductRepository productRepository)
    {
        _productRepository = productRepository;
    }
    
    public async Task<List<Product>> GetProducts()
    {
        var products = await _productRepository.GetProducts();
        return products.Select(x => x.ToRepresentation()).ToList();
    }

    public async Task<Product> GetProduct(Guid id)
    {
        return (await _productRepository.GetProduct(id)).ToRepresentation();
    }

    public async Task<Guid> CreateProduct(ProductModel model)
    {
        return await _productRepository.CreateProduct(model);
    }

    public async Task UpdateProduct(Guid id, ProductModel model)
    {
        await _productRepository.UpdateProduct(id, model);
    }

    public async Task UpdateProductStatus(Guid id, ProductStatus status)
    {
        await _productRepository.UpdateProductStatus(id, status);
    }

    public async Task<bool> ProductExists(Guid id)
    {
        return await _productRepository.ProductExists(id);
    }
}
