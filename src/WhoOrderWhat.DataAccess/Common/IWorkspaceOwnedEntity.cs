namespace WhoOrderWhat.DataAccess.Common;

public interface IWorkspaceOwnedEntity
{
    Guid WorkspaceId { get; set; }
}
