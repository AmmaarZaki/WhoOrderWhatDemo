using WhoOrderWhat.Shared.Customers.Requests;
using WhoOrderWhat.Shared.Ollama.Qwen3.Representations;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Interfaces.Services;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Orders.Representations;
using WhoOrderWhat.Shared.Orders.Request;
using WhoOrderWhat.Shared.Products.Requests;
using WhoOrderWhat.Shared.Solutions.Requests;
using WhoOrderWhat.WebApi.Orders;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace WhoOrderWhat.UnitTests.Orders.Controllers;

public class OrderControllerTests
{
    private readonly Mock<IOrderService> _orderServiceMock;
    private readonly OrderController _controller;

    public OrderControllerTests()
    {
        _orderServiceMock = new Mock<IOrderService>();
        _controller = new OrderController(_orderServiceMock.Object);
    }

    private static ExtractOrderRequest GetExtractOrderRequest(string conversationText)
    {
        return new ExtractOrderRequest
        {
            ConversationText = conversationText
        };
    }
    private static ExtractedOrder GetExtractedOrder(string customerName, string productName, int quantity, DateTime deliveryDate)
    {
        return new ExtractedOrder
        {
            CustomerName = customerName,
            Products =
            [
                new ExtractedProduct
                {
                    ProductName = productName,
                    Quantity = quantity,
                    DeliveryDate = deliveryDate
                }
            ],
            Solutions = []
        };
    }
    private static CreateOrderRequest GetCreateOrderRequest()
    {
        return new CreateOrderRequest
        {
            Customer = new CustomerRequest { Name = "test" },
            Products = new List<ProductOrderRequest>(),
            Solutions = new List<SolutionOrderRequest>(),
            Note = "test"
        };
    }
    private static UpdateOrderRequest GetUpdateOrderRequest()
    {
        return new UpdateOrderRequest
        {
            Customer = new CustomerRequest { Name = "test" },
            Products = new List<ProductOrderRequest>(),
            Solutions = new List<SolutionOrderRequest>(),
        };
    }

    [Fact]
    public async Task ExtractOrder_200_Ok()
    {
        //Arrange
        var request = GetExtractOrderRequest("test");
        var extractedOrder = GetExtractedOrder("cust", "test", 1, DateTime.UtcNow);

        _orderServiceMock
            .Setup(x => x.ExtractOrder(It.IsAny<ExtractOrderModel>()))
            .ReturnsAsync(extractedOrder);

        //Act
        var result = await _controller.ExtractOrder(request);

        //Assert
        _orderServiceMock.Verify(
            x => x.ExtractOrder(It.Is<ExtractOrderModel>(m => m.ConversationText == request.ConversationText)),
            Times.Once());
        _orderServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);

        var representation = Assert.IsType<ExtractedOrder>(okObjectResult.Value);
        Assert.Equal(extractedOrder, representation);
    }

    [Fact]
    public async Task CreateOrder_204_NoContent()
    {
        //Arrange
        var request = GetCreateOrderRequest();

        //Act
        var result = await _controller.CreateOrder(request);

        //Assert
        _orderServiceMock.Verify(x => x.CreateOrder(It.IsAny<OrderModel>()), Times.Once());
        _orderServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task GetOrders_200_Ok()
    {
        //Arrange
        var orders = new List<Order>();
        _orderServiceMock.Setup(x => x.GetOrders()).ReturnsAsync(orders);

        //Act
        var result = await _controller.GetOrders();

        //Assert
        _orderServiceMock.Verify(x => x.GetOrders(), Times.Once());
        _orderServiceMock.VerifyNoOtherCalls();

        var okObjectResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(200, okObjectResult.StatusCode);
        Assert.Same(orders, okObjectResult.Value);
    }

    [Fact]
    public async Task UpdateOrder_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        var request = GetUpdateOrderRequest();

        //Act
        var result = await _controller.UpdateOrder(id, request);

        //Assert
        _orderServiceMock.Verify(x => x.UpdateOrder(id, It.IsAny<OrderModel>()), Times.Once());
        _orderServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task UpdateOrderStatus_204_NoContent()
    {
        //Arrange
        var id = Guid.NewGuid();
        const OrderStatus status = OrderStatus.Completed;

        //Act
        var result = await _controller.UpdateOrderStatus(id, status);

        //Assert
        _orderServiceMock.Verify(x => x.UpdateOrderStatus(id, status), Times.Once());
        _orderServiceMock.VerifyNoOtherCalls();

        Assert.IsType<NoContentResult>(result);
    }
}
