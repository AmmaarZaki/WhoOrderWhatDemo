using WhoOrderWhat.DataAccess.Orders.Entities;

namespace WhoOrderWhat.DataAccess.Products.Entities;

public class ProductOrderEntity
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public OrderEntity Order { get; set; } = null!;
    public Guid ProductId { get; set; }
    public ProductEntity Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal PriceAtOrderCreation { get; set; }
    public DateTime DeliveryDate { get; set; }
}
