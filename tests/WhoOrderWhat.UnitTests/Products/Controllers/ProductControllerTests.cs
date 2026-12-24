using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Interfaces.Services;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Products.Representation;
using WhoOrderWhat.Shared.Products.Requests;
using WhoOrderWhat.WebApi.Products;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace WhoOrderWhat.UnitTests.Products.Controllers;

public class ProductControllerTests
{
    private readonly Mock<IProductService> _productServiceMock;
    private readonly ProductController _controller;

    public ProductControllerTests()
    {
        _productServiceMock = new Mock<IProductService>();
        _controller = new ProductController(_productServiceMock.Object);
    }

    private static Product GetProduct(Guid id, string name)
    {
        return new Product
        {
            Id = id,
            Name = name,
            Price = 9.99m,
            Status = ProductStatus.Active
        };
    }

    private static ProductRequest GetProductRequest(string name)
    {
        return new ProductRequest
        {
            Name = name,
            Price = 9.99m,
            Status = ProductStatus.Active
        };
    }

    [Fact]
    public async Task GetProducts_200_Ok()
    {
        //Arrange
        var products = new List<Product>();
        _productServiceMock.Setup(x => x.GetProducts()).ReturnsAsync(products);

        //Act
        var result = await _controller.GetProducts();

        //Assert
        _productServiceMock.Verify(x => x.GetProducts(), Times.Once());
        _productServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);
        Assert.Same(products, okObjectResult.Value);
    }

    [Fact]
    public async Task GetProduct_200_Ok()
    {
        //Arrange
        var id = Guid.NewGuid();
        var product = GetProduct(id, "test");
        _productServiceMock.Setup(x => x.GetProduct(id)).ReturnsAsync(product);

        //Act
        var result = await _controller.GetProduct(id);

        //Assert
        _productServiceMock.Verify(x => x.GetProduct(id), Times.Once());
        _productServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);
        Assert.Same(product, okObjectResult.Value);
    }

    [Fact]
    public async Task CreateProduct_204_NoContent()
    {
        //Arrange
        var request = GetProductRequest("test");

        //Act
        var result = await _controller.CreateProduct(request);

        //Assert
        _productServiceMock.Verify(x => x.CreateProduct(It.IsAny<ProductModel>()), Times.Once());
        _productServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateProduct_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        var request = GetProductRequest("test");

        //Act
        var result = await _controller.UpdateProduct(id, request);

        //Assert
        _productServiceMock.Verify(x => x.UpdateProduct(id, It.IsAny<ProductModel>()), Times.Once());
        _productServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateProductStatus_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        const ProductStatus status = ProductStatus.Inactive;

        //Act
        var result = await _controller.UpdateProductStatus(id, status);

        //Assert
        _productServiceMock.Verify(x => x.UpdateProductStatus(id, status), Times.Once());
        _productServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }
}
