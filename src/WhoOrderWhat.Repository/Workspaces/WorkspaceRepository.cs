using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Workspaces.Entities;
using WhoOrderWhat.Shared.Workspaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.Repository.Workspaces;

public class WorkspaceRepository : IWorkspaceRepository
{
    // Saves a write on every request; the idle limit is hours, so minutes of slack do not matter.
    private static readonly TimeSpan TouchInterval = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _appDbContext;
    private readonly WorkspaceSettings _settings;

    public WorkspaceRepository(AppDbContext appDbContext, IOptions<WorkspaceSettings> settings)
    {
        _appDbContext = appDbContext;
        _settings = settings.Value;
    }

    public async Task<bool> Touch(Guid id)
    {
        var now = DateTime.UtcNow;
        var expiry = now.AddHours(-_settings.IdleHours);

        var lastSeen = await _appDbContext.Workspaces
            .Where(x => x.Id == id && x.LastSeenAt > expiry)
            .Select(x => (DateTime?)x.LastSeenAt)
            .FirstOrDefaultAsync();

        if (lastSeen is null)
            return false;

        if (now - lastSeen < TouchInterval)
            return true;

        return await _appDbContext.Workspaces
            .Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(w => w.LastSeenAt, now)) == 1;
    }

    public Task<int> CountWorkspaces() => _appDbContext.Workspaces.CountAsync();

    public async Task<Guid> CreateSeededWorkspace()
    {
        var now = DateTime.UtcNow;
        var workspace = new WorkspaceEntity { Id = Guid.NewGuid(), CreatedAt = now, LastSeenAt = now };

        _appDbContext.Workspaces.Add(workspace);
        SampleData.AddTo(_appDbContext, workspace.Id, now);
        await _appDbContext.SaveChangesAsync();

        return workspace.Id;
    }

    public async Task ResetWorkspace(Guid id)
    {
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        await DeleteContents([id]);
        SampleData.AddTo(_appDbContext, id, DateTime.UtcNow);
        await _appDbContext.SaveChangesAsync();

        await transaction.CommitAsync();
    }

    public async Task<int> PurgeIdleSince(DateTime cutoff)
    {
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        // Locked so a visitor returning at this moment cannot revive a half-deleted workspace.
        var ids = await _appDbContext.Database
            .SqlQuery<Guid>($"""SELECT "Id" FROM "Workspaces" WHERE "LastSeenAt" < {cutoff} FOR UPDATE""")
            .ToListAsync();

        await DeleteContents(ids);
        await _appDbContext.Workspaces.Where(x => ids.Contains(x.Id)).ExecuteDeleteAsync();

        await transaction.CommitAsync();
        return ids.Count;
    }

    // Orders go first: they reference customers and the catalogue, and take their lines with them.
    private async Task DeleteContents(List<Guid> ids)
    {
        await _appDbContext.Orders.IgnoreQueryFilters().Where(x => ids.Contains(x.WorkspaceId)).ExecuteDeleteAsync();
        await _appDbContext.Customers.IgnoreQueryFilters().Where(x => ids.Contains(x.WorkspaceId)).ExecuteDeleteAsync();
        await _appDbContext.Products.IgnoreQueryFilters().Where(x => ids.Contains(x.WorkspaceId)).ExecuteDeleteAsync();
        await _appDbContext.Solutions.IgnoreQueryFilters().Where(x => ids.Contains(x.WorkspaceId)).ExecuteDeleteAsync();
    }
}
