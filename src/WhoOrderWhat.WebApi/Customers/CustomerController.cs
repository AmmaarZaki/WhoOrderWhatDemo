using WhoOrderWhat.Shared.Customers.Interfaces.Services;
using WhoOrderWhat.Shared.Customers.Mappers;
using WhoOrderWhat.Shared.Customers.Requests;
using Microsoft.AspNetCore.Mvc;

namespace WhoOrderWhat.WebApi.Customers;

[ApiController]
[Route("api/customers")]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomerController(ICustomerService customerService)
    {
        _customerService = customerService;
    }
    
    [HttpGet]
    public async Task<IActionResult> GetCustomers()
    {
        return Ok(await _customerService.GetCustomers());
    }
    
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetCustomer([FromRoute] Guid id)
    {
        return Ok(await _customerService.GetCustomer(id));
    }
    
    [HttpPost("create")]
    public async Task<IActionResult> CreateCustomer([FromBody] CustomerRequest request)
    {
        await _customerService.CreateCustomer(request.ToModel());
        return NoContent();
    }
    
    [HttpPatch("{id:guid}/update")]
    public async Task<IActionResult> UpdateCustomer([FromRoute] Guid id, [FromBody] CustomerRequest request)
    {
        await _customerService.UpdateCustomer(id, request.ToModel());
        return NoContent();
    }
    
}
