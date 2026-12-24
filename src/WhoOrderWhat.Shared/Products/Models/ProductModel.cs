using WhoOrderWhat.Shared.Products.Enums;

namespace WhoOrderWhat.Shared.Products.Models;

public class ProductModel
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public ProductStatus Status { get; set; }
}
