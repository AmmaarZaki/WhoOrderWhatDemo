namespace WhoOrderWhat.Shared.Workspaces;

public class WorkspaceSettings
{
    public int IdleHours { get; set; } = 24;

    /// <summary>Upper bound on live workspaces, so bots cannot fill the database.</summary>
    public int MaxWorkspaces { get; set; } = 2000;
}
