using WhoOrderWhat.Shared.Workspaces.Interfaces;

namespace WhoOrderWhat.WebApi.Workspaces;

/// <summary>Set once per request, after the visitor's cookie has been checked against the database.</summary>
public class CurrentWorkspace : ICurrentWorkspace
{
    public Guid WorkspaceId { get; set; }
}
