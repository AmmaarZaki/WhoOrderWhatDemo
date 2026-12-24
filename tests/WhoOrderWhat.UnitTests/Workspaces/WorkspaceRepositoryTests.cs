using WhoOrderWhat.DataAccess;
using WhoOrderWhat.Repository.Workspaces;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Workspaces;
using WhoOrderWhat.UnitTests.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.UnitTests.Workspaces;

public class WorkspaceRepositoryTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _postgres;

    public WorkspaceRepositoryTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    private static WorkspaceRepository RepositoryOn(AppDbContext context) =>
        new(context, Options.Create(new WorkspaceSettings { IdleHours = 24 }));

    private async Task<Guid> Create()
    {
        await using var context = _postgres.NewContext();
        return await RepositoryOn(context).CreateSeededWorkspace();
    }

    private async Task MakeIdle(Guid id, int hours)
    {
        await using var context = _postgres.NewContext();
        var lastSeen = DateTime.UtcNow.AddHours(-hours);
        await context.Workspaces.Where(x => x.Id == id)
            .ExecuteUpdateAsync(x => x.SetProperty(w => w.LastSeenAt, lastSeen));
    }

    [PostgresFact]
    public async Task CreateSeededWorkspace_FillsItWithTheBakery()
    {
        var id = await Create();

        await using var context = _postgres.NewContext(id);
        Assert.Equal(5, await context.Customers.CountAsync());
        Assert.Equal(8, await context.Products.CountAsync());
        Assert.Equal(3, await context.Solutions.CountAsync());
        Assert.Equal([1, 2, 3, 4], await context.Orders.Select(x => x.Number).Order().ToListAsync());
    }

    [PostgresFact]
    public async Task ResetWorkspace_RestoresSampleData_WithoutTouchingOtherVisitors()
    {
        var mine = await Create();
        var theirs = await Create();
        foreach (var id in new[] { mine, theirs })
        {
            await using var edit = _postgres.NewContext(id);
            await edit.Customers.ExecuteUpdateAsync(x => x.SetProperty(c => c.Name, "Edited"));
        }

        await using (var context = _postgres.NewContext(mine))
        {
            await RepositoryOn(context).ResetWorkspace(mine);
        }

        await using var mineAfter = _postgres.NewContext(mine);
        await using var theirsAfter = _postgres.NewContext(theirs);
        Assert.False(await mineAfter.Customers.AnyAsync(x => x.Name == "Edited"));
        Assert.Equal(5, await mineAfter.Customers.CountAsync());
        Assert.True(await theirsAfter.Customers.AllAsync(x => x.Name == "Edited"));
    }

    [PostgresFact]
    public async Task IdleWorkspaces_AreRefusedAndThenPurged()
    {
        var idle = await Create();
        var active = await Create();
        await MakeIdle(idle, hours: 25);

        await using var context = _postgres.NewContext();
        var repository = RepositoryOn(context);
        Assert.False(await repository.Touch(idle));
        Assert.True(await repository.Touch(active));

        await repository.PurgeIdleSince(DateTime.UtcNow.AddHours(-24));

        Assert.False(await context.Workspaces.AnyAsync(x => x.Id == idle));
        Assert.False(await context.Orders.IgnoreQueryFilters().AnyAsync(x => x.WorkspaceId == idle));
        Assert.True(await context.Orders.IgnoreQueryFilters().AnyAsync(x => x.WorkspaceId == active));
    }

    [PostgresFact]
    public async Task SaveChanges_RefusesRecordsBeyondTheLimit()
    {
        var id = await Create();
        await using var context = _postgres.NewContext(id);
        for (var i = 0; i < AppDbContext.MaxRecordsPerType; i++)
        {
            context.Customers.Add(new() { Name = $"Customer {i}" });
        }

        await Assert.ThrowsAsync<ConflictException>(() => context.SaveChangesAsync());
    }
}
