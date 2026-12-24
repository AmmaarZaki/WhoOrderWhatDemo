using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Products.Mappers;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Interfaces.Repositories;
using WhoOrderWhat.Shared.Products.Models;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.Repository.Products;

public class ProductRepository : IProductRepository
{
    private readonly AppDbContext _appDbContext;

    public ProductRepository(AppDbContext appDbContext)
    {
        _appDbContext = appDbContext;
    }
    public async Task<Guid> CreateProduct(ProductModel model)
    {
        var productEntity = model.ToEntity();
        await _appDbContext.Products.AddAsync(productEntity);
        await _appDbContext.SaveChangesAsync();
        return productEntity.Id;
    }

    public async Task<bool> ProductExists(Guid id)
    {
        return await _appDbContext.Products.AnyAsync(x => x.Id == id);
    }

    public async Task<List<ProductModel>> GetProducts()
    {
        var productEntities = await _appDbContext.Products
            .AsNoTracking()
            .ToListAsync();
        
        return productEntities.Select(x => x.ToModel()).ToList();
    }

    public async Task<ProductModel> GetProduct(Guid id)
    {
        var productEntity = await _appDbContext.Products.FirstOrDefaultAsync(x => x.Id == id);
        
        return productEntity is null
            ? throw new NotFoundException($"Product '{id}' was not found.")
            : productEntity.ToModel();
    }

    public async Task UpdateProduct(Guid id, ProductModel model)
    {
        var productEntity = await _appDbContext.Products.FirstOrDefaultAsync(x => x.Id == id);

        if (productEntity is null)
        {
            throw new NotFoundException($"Product '{id}' was not found.");
        }
        
        productEntity.Name = model.Name;
        productEntity.Price = model.Price;
        
        await _appDbContext.SaveChangesAsync();
    }

    public async Task UpdateProductStatus(Guid id, ProductStatus status)
    {
        var productEntity = await _appDbContext.Products.FirstOrDefaultAsync(x => x.Id == id);

        if (productEntity is null)
        {
            throw new NotFoundException($"Product '{id}' was not found.");
        }
        
        productEntity.Status = status;
        
        await _appDbContext.SaveChangesAsync();
    }
}
