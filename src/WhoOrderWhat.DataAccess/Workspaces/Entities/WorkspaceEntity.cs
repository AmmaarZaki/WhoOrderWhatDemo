namespace WhoOrderWhat.DataAccess.Workspaces.Entities;

public class WorkspaceEntity
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSeenAt { get; set; }
}
