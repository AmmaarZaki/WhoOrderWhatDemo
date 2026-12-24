using WhoOrderWhat.Service.Customers;
using WhoOrderWhat.Shared.Customers.Interfaces.Repositories;
using WhoOrderWhat.Shared.Customers.Models;
using Moq;

namespace WhoOrderWhat.UnitTests.Customers.Services;

public class CustomerServiceTests
{
    private readonly Mock<ICustomerRepository> _customerRepositoryMock;
    private readonly CustomerService _service;

    public CustomerServiceTests()
    {
        _customerRepositoryMock = new Mock<ICustomerRepository>();
        _service = new CustomerService(_customerRepositoryMock.Object);
    }

    private static CustomerModel GetCustomerModel(Guid id) =>
        new() { Id = id, Name = "cust", Email = "e@e.com" };

    [Fact]
    public async Task GetCustomers_MapsToRepresentations()
    {
        //Arrange
        var id = Guid.NewGuid();
        _customerRepositoryMock
            .Setup(x => x.GetCustomers())
            .ReturnsAsync(new List<CustomerModel> { GetCustomerModel(id) });

        //Act
        var result = await _service.GetCustomers();

        //Assert
        var customer = Assert.Single(result);
        Assert.Equal(id, customer.Id);
        Assert.Equal("cust", customer.Name);
        _customerRepositoryMock.Verify(x => x.GetCustomers(), Times.Once());
    }

    [Fact]
    public async Task GetCustomer_MapsToRepresentation()
    {
        //Arrange
        var id = Guid.NewGuid();
        _customerRepositoryMock.Setup(x => x.GetCustomer(id)).ReturnsAsync(GetCustomerModel(id));

        //Act
        var result = await _service.GetCustomer(id);

        //Assert
        Assert.Equal(id, result.Id);
        _customerRepositoryMock.Verify(x => x.GetCustomer(id), Times.Once());
    }

    [Fact]
    public async Task CreateCustomer_DelegatesToRepository()
    {
        //Arrange
        var model = GetCustomerModel(Guid.NewGuid());

        //Act
        await _service.CreateCustomer(model);

        //Assert
        _customerRepositoryMock.Verify(x => x.CreateCustomer(model), Times.Once());
    }

    [Fact]
    public async Task UpdateCustomer_DelegatesToRepository()
    {
        //Arrange
        var id = Guid.NewGuid();
        var model = GetCustomerModel(id);

        //Act
        await _service.UpdateCustomer(id, model);

        //Assert
        _customerRepositoryMock.Verify(x => x.UpdateCustomer(id, model), Times.Once());
    }
}
