using WhoOrderWhat.DataAccess.Common;
using WhoOrderWhat.Shared.Solutions.Enums;

namespace WhoOrderWhat.DataAccess.Solutions.Entities;

public class SolutionEntity : IWorkspaceOwnedEntity
{
    public Guid Id { get; set; }
    public Guid WorkspaceId { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public SolutionStatus Status { get; set; }
}
