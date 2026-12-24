using WhoOrderWhat.Shared.Customers.Interfaces.Services;
using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Customers.Representation;
using WhoOrderWhat.Shared.Customers.Requests;
using WhoOrderWhat.WebApi.Customers;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace WhoOrderWhat.UnitTests.Customers.Controllers;

public class CustomerControllerTests
{
    private readonly Mock<ICustomerService> _customerServiceMock;
    private readonly CustomerController _controller;

    public CustomerControllerTests()
    {
        _customerServiceMock = new Mock<ICustomerService>();
        _controller = new CustomerController(_customerServiceMock.Object);
    }

    private static Customer GetCustomer(Guid id, string name)
    {
        return new Customer
        {
            Id = id,
            Name = name,
            Email = "test@test.com"
        };
    }

    private static CustomerRequest GetCustomerRequest(string name)
    {
        return new CustomerRequest
        {
            Name = name
        };
    }

    [Fact]
    public async Task GetCustomers_200_Ok()
    {
        //Arrange
        var customers = new List<Customer>();
        _customerServiceMock.Setup(x => x.GetCustomers()).ReturnsAsync(customers);

        //Act
        var result = await _controller.GetCustomers();

        //Assert
        _customerServiceMock.Verify(x => x.GetCustomers(), Times.Once());
        _customerServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);
        Assert.Same(customers, okObjectResult.Value);
    }

    [Fact]
    public async Task GetCustomer_200_Ok()
    {
        //Arrange
        var id = Guid.NewGuid();
        var customer = GetCustomer(id, "test");
        _customerServiceMock.Setup(x => x.GetCustomer(id)).ReturnsAsync(customer);

        //Act
        var result = await _controller.GetCustomer(id);

        //Assert
        _customerServiceMock.Verify(x => x.GetCustomer(id), Times.Once());
        _customerServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);
        Assert.Same(customer, okObjectResult.Value);
    }

    [Fact]
    public async Task CreateCustomer_204_NoContent()
    {
        //Arrange
        var request = GetCustomerRequest("test");

        //Act
        var result = await _controller.CreateCustomer(request);

        //Assert
        _customerServiceMock.Verify(x => x.CreateCustomer(It.IsAny<CustomerModel>()), Times.Once());
        _customerServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateCustomer_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        var request = GetCustomerRequest("test");

        //Act
        var result = await _controller.UpdateCustomer(id, request);

        //Assert
        _customerServiceMock.Verify(x => x.UpdateCustomer(id, It.IsAny<CustomerModel>()), Times.Once());
        _customerServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }
}
