using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.Repository.Products;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.UnitTests.Common;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.UnitTests.Products.Repositories;

public class ProductRepositoryTests
{
    private static readonly TestCurrentWorkspace CurrentWorkspace = new(Guid.NewGuid());

    private static DbContextOptions<AppDbContext> NewOptions() =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    [Fact]
    public async Task CreateProduct_PersistsAndReturnsGeneratedId()
    {
        //Arrange
        var options = NewOptions();
        Guid returnedId;

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            returnedId = await new ProductRepository(context)
                .CreateProduct(new ProductModel { Name = "prod", Price = 10m, Status = ProductStatus.Active });
        }

        //Assert
        Assert.NotEqual(Guid.Empty, returnedId);
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var product = await context.Products.SingleAsync();
            Assert.Equal(returnedId, product.Id);
            Assert.Equal("prod", product.Name);
        }
    }

    [Fact]
    public async Task ProductExists_ReturnsTrue_WhenProductExists()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Products.Add(new ProductEntity { Id = id, Name = "prod", Price = 10m, Status = ProductStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act & Assert
        await using var context = new AppDbContext(options, CurrentWorkspace);
        Assert.True(await new ProductRepository(context).ProductExists(id));
    }

    [Fact]
    public async Task ProductExists_ReturnsFalse_WhenProductMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);

        //Act & Assert
        Assert.False(await new ProductRepository(context).ProductExists(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetProducts_ReturnsAllProducts()
    {
        //Arrange
        var options = NewOptions();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Products.AddRange(
                new ProductEntity { Id = Guid.NewGuid(), Name = "a", Price = 1m, Status = ProductStatus.Active },
                new ProductEntity { Id = Guid.NewGuid(), Name = "b", Price = 2m, Status = ProductStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new ProductRepository(context).GetProducts();

        //Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetProduct_ReturnsProduct()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Products.Add(new ProductEntity { Id = id, Name = "prod", Price = 10m, Status = ProductStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new ProductRepository(context).GetProduct(id);

        //Assert
        Assert.Equal(id, result.Id);
        Assert.Equal("prod", result.Name);
    }

    [Fact]
    public async Task GetProduct_Throws_WhenProductMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new ProductRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.GetProduct(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateProduct_UpdatesFields()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Products.Add(new ProductEntity { Id = id, Name = "old", Price = 1m, Status = ProductStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new ProductRepository(context).UpdateProduct(id, new ProductModel
            {
                Id = id,
                Name = "new",
                Price = 99m,
                Status = ProductStatus.Inactive
            });
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var product = await context.Products.SingleAsync();
            Assert.Equal("new", product.Name);
            Assert.Equal(99m, product.Price);
            // Status is only changed via UpdateProductStatus, so UpdateProduct leaves it as seeded.
            Assert.Equal(ProductStatus.Active, product.Status);
        }
    }

    [Fact]
    public async Task UpdateProduct_Throws_WhenProductMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new ProductRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            repository.UpdateProduct(Guid.NewGuid(), new ProductModel { Name = "x" }));
    }

    [Fact]
    public async Task UpdateProductStatus_UpdatesStatus()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Products.Add(new ProductEntity { Id = id, Name = "prod", Price = 10m, Status = ProductStatus.Active });
            await seed.SaveChangesAsync();
        }

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new ProductRepository(context).UpdateProductStatus(id, ProductStatus.Inactive);
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var product = await context.Products.SingleAsync();
            Assert.Equal(ProductStatus.Inactive, product.Status);
        }
    }

    [Fact]
    public async Task UpdateProductStatus_Throws_WhenProductMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new ProductRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            repository.UpdateProductStatus(Guid.NewGuid(), ProductStatus.Inactive));
    }
}
