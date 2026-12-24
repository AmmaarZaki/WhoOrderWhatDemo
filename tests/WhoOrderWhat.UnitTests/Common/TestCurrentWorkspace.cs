using WhoOrderWhat.Shared.Workspaces.Interfaces;

namespace WhoOrderWhat.UnitTests.Common;

public sealed class TestCurrentWorkspace : ICurrentWorkspace
{
    public TestCurrentWorkspace(Guid workspaceId)
    {
        WorkspaceId = workspaceId;
    }

    public Guid WorkspaceId { get; set; }
}
