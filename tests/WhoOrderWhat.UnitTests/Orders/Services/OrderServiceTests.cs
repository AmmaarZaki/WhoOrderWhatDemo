using WhoOrderWhat.Service.Orders;
using WhoOrderWhat.Shared.Customers.Interfaces.Services;
using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Customers.Representation;
using WhoOrderWhat.Shared.Extraction.Interfaces;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Interfaces.Repositories;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Interfaces.Services;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Products.Representation;
using WhoOrderWhat.Shared.Solutions.Interfaces.Services;
using WhoOrderWhat.Shared.Solutions.Representation;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.UnitTests.Common;
using Moq;

namespace WhoOrderWhat.UnitTests.Orders.Services;

public class OrderServiceTests
{
    private readonly Mock<IExtractionClient> _extractionMock;
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly Mock<ICustomerService> _customerServiceMock;
    private readonly Mock<IProductService> _productServiceMock;
    private readonly Mock<ISolutionService> _solutionServiceMock;
    private readonly OrderService _service;

    public OrderServiceTests()
    {
        _extractionMock = new Mock<IExtractionClient>();
        _orderRepositoryMock = new Mock<IOrderRepository>();
        _customerServiceMock = new Mock<ICustomerService>();
        _productServiceMock = new Mock<IProductService>();
        _solutionServiceMock = new Mock<ISolutionService>();

        _customerServiceMock.Setup(x => x.GetCustomers()).ReturnsAsync(new List<Customer>());
        _productServiceMock.Setup(x => x.GetProducts()).ReturnsAsync(new List<Product>());
        _solutionServiceMock.Setup(x => x.GetSolutions()).ReturnsAsync(new List<Solution>());

        _service = new OrderService(
            _extractionMock.Object,
            _orderRepositoryMock.Object,
            _customerServiceMock.Object,
            _productServiceMock.Object,
            _solutionServiceMock.Object,
            new TestVisitorClock());
    }

    private static CustomerModel GetCustomer(Guid id) =>
        new() { Id = id, Name = "cust", Email = "e@e.com" };

    private static ProductOrderModel GetProduct(Guid id, decimal price = 10m, int quantity = 1) =>
        new()
        {
            Id = id,
            Name = "prod",
            Price = price,
            Status = ProductStatus.Active,
            Quantity = quantity,
            PriceAtOrderCreation = price,
            DeliveryDate = DateTime.UtcNow
        };

    private static OrderModel GetOrderModel(CustomerModel customer, List<ProductOrderModel> products) =>
        new()
        {
            Id = Guid.NewGuid(),
            Number = 7,
            Customer = customer,
            Products = products,
            Solutions = [],
            TotalPrice = 20m,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending
        };

    [Fact]
    public async Task CreateOrder_CreatesCustomerAndSetsId_WhenCustomerDoesNotExist()
    {
        //Arrange
        var customer = GetCustomer(Guid.Empty);
        var model = GetOrderModel(customer, new List<ProductOrderModel>());
        var newCustomerId = Guid.NewGuid();

        _customerServiceMock.Setup(x => x.CustomerExists(Guid.Empty)).ReturnsAsync(false);
        _customerServiceMock.Setup(x => x.CreateCustomer(customer)).ReturnsAsync(newCustomerId);

        //Act
        await _service.CreateOrder(model);

        //Assert
        Assert.Equal(newCustomerId, model.Customer.Id);
        _customerServiceMock.Verify(x => x.CreateCustomer(customer), Times.Once());
    }

    [Fact]
    public async Task CreateOrder_DoesNotCreateCustomer_WhenCustomerExists()
    {
        //Arrange
        var customerId = Guid.NewGuid();
        var model = GetOrderModel(GetCustomer(customerId), new List<ProductOrderModel>());

        _customerServiceMock.Setup(x => x.CustomerExists(customerId)).ReturnsAsync(true);

        //Act
        await _service.CreateOrder(model);

        //Assert
        Assert.Equal(customerId, model.Customer.Id);
        _customerServiceMock.Verify(x => x.CreateCustomer(It.IsAny<CustomerModel>()), Times.Never());
    }

    [Fact]
    public async Task CreateOrder_CreatesProductAndSetsId_WhenProductDoesNotExist()
    {
        //Arrange
        var product = GetProduct(Guid.Empty);
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), new List<ProductOrderModel> { product });
        var newProductId = Guid.NewGuid();

        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);
        _productServiceMock.Setup(x => x.ProductExists(Guid.Empty)).ReturnsAsync(false);
        _productServiceMock.Setup(x => x.CreateProduct(product)).ReturnsAsync(newProductId);

        //Act
        await _service.CreateOrder(model);

        //Assert
        Assert.Equal(newProductId, product.Id);
        _productServiceMock.Verify(x => x.CreateProduct(product), Times.Once());
    }

    [Fact]
    public async Task CreateOrder_DoesNotCreateProduct_WhenProductExists()
    {
        //Arrange
        var productId = Guid.NewGuid();
        var product = GetProduct(productId);
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), new List<ProductOrderModel> { product });

        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);
        _productServiceMock.Setup(x => x.ProductExists(productId)).ReturnsAsync(true);

        //Act
        await _service.CreateOrder(model);

        //Assert
        Assert.Equal(productId, product.Id);
        _productServiceMock.Verify(x => x.CreateProduct(It.IsAny<ProductModel>()), Times.Never());
    }

    [Fact]
    public async Task CreateOrder_ComputesTotalPriceFromProducts()
    {
        //Arrange
        var products = new List<ProductOrderModel>
        {
            GetProduct(Guid.NewGuid(), price: 10m, quantity: 2),
            GetProduct(Guid.NewGuid(), price: 5m, quantity: 3)
        };
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), products);

        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);
        _productServiceMock.Setup(x => x.ProductExists(It.IsAny<Guid>())).ReturnsAsync(true);

        //Act
        await _service.CreateOrder(model);

        //Assert
        Assert.Equal(35m, model.TotalPrice);
    }

    [Fact]
    public async Task CreateOrder_SetsOrderDateToUtcNow()
    {
        //Arrange
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), new List<ProductOrderModel>());
        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);

        //Act
        var before = DateTime.UtcNow;
        await _service.CreateOrder(model);
        var after = DateTime.UtcNow;

        //Assert
        Assert.InRange(model.OrderDate, before, after);
    }

    [Fact]
    public async Task CreateOrder_PersistsOrderViaRepository()
    {
        //Arrange
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), new List<ProductOrderModel>());
        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);

        //Act
        await _service.CreateOrder(model);

        //Assert
        _orderRepositoryMock.Verify(x => x.CreateOrder(model), Times.Once());
    }

    [Fact]
    public async Task ExtractOrder_MapsExtractedOrderToRepresentation()
    {
        //Arrange
        var extractModel = new ExtractOrderModel { ConversationText = "two widgets please" };
        _extractionMock
            .Setup(x => x.ExtractOrder(It.IsAny<ExtractOrderModel>()))
            .ReturnsAsync(new ExtractedOrderModel
            {
                CustomerName = "cust",
                Products = [new ExtractedProductModel { ProductName = "widget", Quantity = 4, DeliveryDate = null }],
                Solutions =
                [
                    new ExtractedSolutionModel { SolutionName = "consult", DeliveryDate = null, DeliveryTime = "9 am" },
                    new ExtractedSolutionModel { SolutionName = "class", DeliveryDate = "2026-07-20", DeliveryTime = "9 am" }
                ]
            });

        //Act
        var result = await _service.ExtractOrder(extractModel);

        //Assert
        Assert.Equal("cust", result.CustomerName);
        var product = Assert.Single(result.Products);
        Assert.Equal("widget", product.ProductName);
        Assert.Equal(4, product.Quantity);
        Assert.Null(product.DeliveryDate);
        Assert.Equal(2, result.Solutions.Count);
        var consult = Assert.Single(result.Solutions, x => x.SolutionName == "consult");
        Assert.Null(consult.DeliveryDate);
        var solutionClass = Assert.Single(result.Solutions, x => x.SolutionName == "class");
        Assert.Equal(new DateTime(2026, 7, 20, 9, 0, 0), solutionClass.DeliveryDate);
        _extractionMock.Verify(x => x.ExtractOrder(extractModel), Times.Once());
    }

    [Fact]
    public async Task ExtractOrder_FeedsKnownCatalogueNamesToOllamaClient()
    {
        //Arrange
        var extractModel = new ExtractOrderModel { ConversationText = "two widgets please" };

        _customerServiceMock.Setup(x => x.GetCustomers()).ReturnsAsync(new List<Customer>
        {
            new() { Id = Guid.NewGuid(), Name = "Sarah Tan", Email = "s@e.com" }
        });
        _productServiceMock.Setup(x => x.GetProducts()).ReturnsAsync(new List<Product>
        {
            new() { Id = Guid.NewGuid(), Name = "Chocolate Cake", Price = 10m, Status = ProductStatus.Active }
        });
        _solutionServiceMock.Setup(x => x.GetSolutions()).ReturnsAsync(new List<Solution>
        {
            new() { Id = Guid.NewGuid(), Name = "Baking Class", Price = 50m }
        });

        _extractionMock
            .Setup(x => x.ExtractOrder(It.IsAny<ExtractOrderModel>()))
            .ReturnsAsync(new ExtractedOrderModel());

        //Act
        await _service.ExtractOrder(extractModel);

        //Assert
        _extractionMock.Verify(x => x.ExtractOrder(It.Is<ExtractOrderModel>(m =>
            m.KnownCustomers.SequenceEqual(new[] { "Sarah Tan" }) &&
            m.KnownProducts.SequenceEqual(new[] { "Chocolate Cake" }) &&
            m.KnownSolutions.SequenceEqual(new[] { "Baking Class" }))), Times.Once());
    }

    [Fact]
    public async Task GetOrders_MapsToRepresentations()
    {
        //Arrange
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), new List<ProductOrderModel> { GetProduct(Guid.NewGuid()) });
        _orderRepositoryMock.Setup(x => x.GetOrders()).ReturnsAsync(new List<OrderModel> { model });

        //Act
        var result = await _service.GetOrders();

        //Assert
        var order = Assert.Single(result);
        Assert.Equal(model.Id, order.Id);
        Assert.Equal(model.Number, order.Number);
        Assert.Equal(model.Customer.Id, order.Customer.Id);
        Assert.Equal(model.TotalPrice, order.TotalPrice);
    }

    [Fact]
    public async Task UpdateOrder_DelegatesToRepository()
    {
        //Arrange
        var id = Guid.NewGuid();
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), new List<ProductOrderModel>());
        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);

        //Act
        await _service.UpdateOrder(id, model);

        //Assert
        _orderRepositoryMock.Verify(x => x.UpdateOrder(id, model), Times.Once());
    }

    [Fact]
    public async Task UpdateOrderStatus_DelegatesToRepository()
    {
        //Arrange
        var id = Guid.NewGuid();

        //Act
        await _service.UpdateOrderStatus(id, OrderStatus.Cancelled);

        //Assert
        _orderRepositoryMock.Verify(x => x.UpdateOrderStatus(id, OrderStatus.Cancelled), Times.Once());
    }

    [Fact]
    public async Task UpdateOrder_IgnoresTheTotalSentByTheClient()
    {
        //Arrange
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), [GetProduct(Guid.NewGuid(), price: 250m, quantity: 2)]);
        model.TotalPrice = 1m;
        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);
        _productServiceMock.Setup(x => x.ProductExists(It.IsAny<Guid>())).ReturnsAsync(true);

        //Act
        await _service.UpdateOrder(Guid.NewGuid(), model);

        //Assert
        Assert.Equal(500m, model.TotalPrice);
    }

    [Fact]
    public async Task UpdateOrder_RefusesACustomerOutsideTheWorkspace()
    {
        //Arrange
        var model = GetOrderModel(GetCustomer(Guid.NewGuid()), []);
        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(false);

        //Act & Assert
        await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateOrder(Guid.NewGuid(), model));
        _orderRepositoryMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CreateOrder_AddsANewProductOnce_WhenItIsOnTwoLines()
    {
        //Arrange
        var friday = GetProduct(Guid.Empty);
        var saturday = GetProduct(Guid.Empty);
        friday.Name = "Lavender Soap";
        saturday.Name = "lavender soap";
        var newId = Guid.NewGuid();
        _customerServiceMock.Setup(x => x.CustomerExists(It.IsAny<Guid>())).ReturnsAsync(true);
        _productServiceMock.Setup(x => x.CreateProduct(It.IsAny<ProductModel>())).ReturnsAsync(newId);

        //Act
        await _service.CreateOrder(GetOrderModel(GetCustomer(Guid.NewGuid()), [friday, saturday]));

        //Assert
        _productServiceMock.Verify(x => x.CreateProduct(It.IsAny<ProductModel>()), Times.Once());
        Assert.Equal(newId, friday.Id);
        Assert.Equal(newId, saturday.Id);
    }
}
