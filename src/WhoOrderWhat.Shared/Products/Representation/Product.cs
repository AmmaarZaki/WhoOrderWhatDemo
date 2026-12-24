using WhoOrderWhat.Shared.Products.Enums;

namespace WhoOrderWhat.Shared.Products.Representation;

public class Product
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public ProductStatus Status { get; set; }
}
