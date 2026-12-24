namespace WhoOrderWhat.Shared.Workspaces.Interfaces.Services;

public interface IWorkspaceService
{
    Task<bool> IsActive(Guid id);
    Task<Guid> CreateWorkspace();
    Task ResetWorkspace(Guid id);
    Task<int> PurgeExpiredWorkspaces();
}
