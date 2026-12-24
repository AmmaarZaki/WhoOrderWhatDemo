using WhoOrderWhat.DataAccess.Common;

namespace WhoOrderWhat.DataAccess.Customers.Entities;

public class CustomerEntity : IWorkspaceOwnedEntity
{
    public Guid Id { get; set; }
    public Guid WorkspaceId { get; set; }
    public required string Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
}
