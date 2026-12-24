using WhoOrderWhat.Service.Products;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Interfaces.Repositories;
using WhoOrderWhat.Shared.Products.Models;
using Moq;

namespace WhoOrderWhat.UnitTests.Products.Services;

public class ProductServiceTests
{
    private readonly Mock<IProductRepository> _productRepositoryMock;
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _productRepositoryMock = new Mock<IProductRepository>();
        _service = new ProductService(_productRepositoryMock.Object);
    }

    private static ProductModel GetProductModel(Guid id) =>
        new() { Id = id, Name = "prod", Price = 10m, Status = ProductStatus.Active };

    [Fact]
    public async Task GetProducts_MapsToRepresentations()
    {
        //Arrange
        var id = Guid.NewGuid();
        _productRepositoryMock
            .Setup(x => x.GetProducts())
            .ReturnsAsync(new List<ProductModel> { GetProductModel(id) });

        //Act
        var result = await _service.GetProducts();

        //Assert
        var product = Assert.Single(result);
        Assert.Equal(id, product.Id);
        Assert.Equal("prod", product.Name);
        _productRepositoryMock.Verify(x => x.GetProducts(), Times.Once());
    }

    [Fact]
    public async Task GetProduct_MapsToRepresentation()
    {
        //Arrange
        var id = Guid.NewGuid();
        _productRepositoryMock.Setup(x => x.GetProduct(id)).ReturnsAsync(GetProductModel(id));

        //Act
        var result = await _service.GetProduct(id);

        //Assert
        Assert.Equal(id, result.Id);
        _productRepositoryMock.Verify(x => x.GetProduct(id), Times.Once());
    }

    [Fact]
    public async Task CreateProduct_DelegatesToRepository()
    {
        //Arrange
        var model = GetProductModel(Guid.NewGuid());

        //Act
        await _service.CreateProduct(model);

        //Assert
        _productRepositoryMock.Verify(x => x.CreateProduct(model), Times.Once());
    }
}
