using WhoOrderWhat.DataAccess.Orders.Entities;

namespace WhoOrderWhat.DataAccess.Solutions.Entities;

// Join entity relating a Solution to an Order. Mirrors ProductOrderEntity but has no Quantity.
public class SolutionOrderEntity
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public OrderEntity Order { get; set; } = null!;
    public Guid SolutionId { get; set; }
    public SolutionEntity Solution { get; set; } = null!;
    public decimal PriceAtOrderCreation { get; set; }
    public DateTime DeliveryDate { get; set; }
}
