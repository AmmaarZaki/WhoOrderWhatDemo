using System.ComponentModel.DataAnnotations;
using WhoOrderWhat.Shared.Customers.Requests;
using WhoOrderWhat.Shared.Products.Requests;
using WhoOrderWhat.Shared.Solutions.Requests;

namespace WhoOrderWhat.Shared.Orders.Request;

public class CreateOrderRequest
{
    public required CustomerRequest Customer { get; set; }
    [MaxLength(50)]
    public required List<ProductOrderRequest> Products { get; set; }
    [MaxLength(50)]
    public required List<SolutionOrderRequest> Solutions { get; set; }
    [StringLength(1000)]
    public string? Note { get; set; }
}
