using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Solutions.Models;

namespace WhoOrderWhat.Shared.Orders.Models;

public class OrderModel
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public required CustomerModel Customer { get; set; }
    public required List<ProductOrderModel> Products { get; set; }
    public required List<SolutionOrderModel> Solutions { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Note { get; set; }
    public OrderStatus Status { get; set; }
}
