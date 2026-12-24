using WhoOrderWhat.DataAccess.Common;
using WhoOrderWhat.DataAccess.Customers.Entities;
using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.DataAccess.Solutions.Entities;
using WhoOrderWhat.Shared.Orders.Enums;

namespace WhoOrderWhat.DataAccess.Orders.Entities;

public class OrderEntity : IWorkspaceOwnedEntity
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public Guid WorkspaceId { get; set; }
    public Guid CustomerId { get; set; }
    public CustomerEntity Customer { get; set; } = null!;
    public List<ProductOrderEntity> Products { get; set; } = [];
    public List<SolutionOrderEntity> Solutions { get; set; } = [];
    public decimal TotalPrice { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Note { get; set; }
    public OrderStatus Status { get; set; }
}
