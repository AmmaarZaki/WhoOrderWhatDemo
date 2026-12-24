namespace WhoOrderWhat.Shared.Workspaces.Interfaces.Repositories;

public interface IWorkspaceRepository
{
    /// <summary>Marks the workspace as in use. Returns false when it does not exist or has expired.</summary>
    Task<bool> Touch(Guid id);

    Task<int> CountWorkspaces();

    /// <summary>Creates a workspace filled with the sample bakery and returns its id.</summary>
    Task<Guid> CreateSeededWorkspace();

    /// <summary>Replaces everything in the workspace with the original sample data.</summary>
    Task ResetWorkspace(Guid id);

    Task<int> PurgeIdleSince(DateTime cutoff);
}
