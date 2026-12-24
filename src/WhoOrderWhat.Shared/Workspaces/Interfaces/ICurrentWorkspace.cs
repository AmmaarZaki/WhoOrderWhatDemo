namespace WhoOrderWhat.Shared.Workspaces.Interfaces;

/// <summary>The visitor's workspace for the current request. Every query filter reads from this.</summary>
public interface ICurrentWorkspace
{
    Guid WorkspaceId { get; }
}
