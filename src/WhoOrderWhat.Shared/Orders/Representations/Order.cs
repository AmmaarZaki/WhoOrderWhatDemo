using WhoOrderWhat.Shared.Customers.Representation;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Products.Representation;
using WhoOrderWhat.Shared.Solutions.Representation;

namespace WhoOrderWhat.Shared.Orders.Representations;

public class Order
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public required Customer Customer { get; set; }

    public required List<ProductOrder> Products { get; set; }
    public required List<SolutionOrder> Solutions { get; set; }

    public decimal TotalPrice { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Note { get; set; }
    public OrderStatus Status { get; set; }
}
