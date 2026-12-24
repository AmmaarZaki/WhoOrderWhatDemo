using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Interfaces.Services;
using WhoOrderWhat.Shared.Orders.Mappers;
using WhoOrderWhat.Shared.Orders.Request;
using WhoOrderWhat.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace WhoOrderWhat.WebApi.Orders;

[ApiController]
[Route("api/orders")]
public class OrderController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrderController(IOrderService orderService)
    {
        _orderService = orderService;
    }
    
    [HttpPost("extract")]
    [ServiceFilter<ExtractionGateFilter>]
    public async Task<IActionResult> ExtractOrder([FromBody] ExtractOrderRequest request)
    {
        return Ok(await _orderService.ExtractOrder(request.ToModel()));
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequest request)
    {
        await _orderService.CreateOrder(request.ToCreateModel());
        return NoContent();
    }

    [HttpGet]
    public async Task<IActionResult> GetOrders()
    {
        return Ok(await _orderService.GetOrders());
    }
    
    [HttpPatch("{id:guid}/update")]
    public async Task<IActionResult> UpdateOrder([FromRoute] Guid id, [FromBody] UpdateOrderRequest request)
    {
        await _orderService.UpdateOrder(id, request.ToUpdateModel());
        return NoContent();
    }
    
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateOrderStatus([FromRoute] Guid id, [FromBody] OrderStatus status)
    {
        // Guard against undefined enum values (e.g. a client sending a status the API doesn't know):
        // without this, EF's string conversion would persist the raw number (e.g. "3") instead of a name.
        if (!Enum.IsDefined(status))
        {
            return BadRequest($"'{(int)status}' is not a valid order status.");
        }

        await _orderService.UpdateOrderStatus(id, status);
        return NoContent();
    }
}
