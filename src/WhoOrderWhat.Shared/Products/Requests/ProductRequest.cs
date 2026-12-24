using System.ComponentModel.DataAnnotations;
using WhoOrderWhat.Shared.Products.Enums;

namespace WhoOrderWhat.Shared.Products.Requests;

public class ProductRequest
{
    public Guid Id { get; set; }
    [StringLength(300, MinimumLength = 1)]
    public required string Name { get; set; }
    [Range(0, 1_000_000)]
    public decimal Price { get; set; }
    [EnumDataType(typeof(ProductStatus))]
    public ProductStatus Status { get; set; }
}
