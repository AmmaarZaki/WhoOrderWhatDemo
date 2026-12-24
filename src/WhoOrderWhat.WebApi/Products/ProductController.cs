using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Interfaces.Services;
using WhoOrderWhat.Shared.Products.Mappers;
using WhoOrderWhat.Shared.Products.Requests;
using Microsoft.AspNetCore.Mvc;

namespace WhoOrderWhat.WebApi.Products;

[ApiController]
[Route("api/products")]
public class ProductController : ControllerBase
{
    private  readonly IProductService _productService;
    
    public ProductController(IProductService productService)
    {
        _productService = productService;
    }
    
    [HttpGet]
    public async Task<IActionResult> GetProducts()
    {
        return Ok(await _productService.GetProducts());
    }
    
    
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetProduct([FromRoute] Guid id)
    {
        return Ok(await _productService.GetProduct(id));
    }
    
    
    [HttpPost("create")]
    public async Task<IActionResult> CreateProduct([FromBody] ProductRequest request)
    {
        await _productService.CreateProduct(request.ToModel());
        return NoContent();
    }
    
    
    [HttpPatch("{id:guid}/update")]
    public async Task<IActionResult> UpdateProduct([FromRoute] Guid id, [FromBody] ProductRequest request)
    {
        await _productService.UpdateProduct(id, request.ToModel());
        return NoContent();
    }
    
    
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateProductStatus([FromRoute] Guid id, [FromBody] ProductStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            return BadRequest($"'{(int)status}' is not a valid product status.");
        }

        await _productService.UpdateProductStatus(id, status);
        return NoContent();
    }
}
