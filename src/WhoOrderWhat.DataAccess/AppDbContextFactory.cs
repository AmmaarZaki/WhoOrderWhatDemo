using WhoOrderWhat.Shared.Workspaces.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WhoOrderWhat.DataAccess;

// Design-time factory so `dotnet ef` can build the context without the WebApi host / an HTTP request.
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=design-time-only")
            .Options;

        return new AppDbContext(options, new DesignTimeWorkspace());
    }

    private sealed class DesignTimeWorkspace : ICurrentWorkspace
    {
        public Guid WorkspaceId => Guid.Empty;
    }
}
