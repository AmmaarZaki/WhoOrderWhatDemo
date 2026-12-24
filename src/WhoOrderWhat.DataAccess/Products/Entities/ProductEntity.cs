using WhoOrderWhat.DataAccess.Common;
using WhoOrderWhat.Shared.Products.Enums;

namespace WhoOrderWhat.DataAccess.Products.Entities;

public class ProductEntity : IWorkspaceOwnedEntity
{
    public Guid Id { get; set; }
    public Guid WorkspaceId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public ProductStatus Status { get; set; }
}
