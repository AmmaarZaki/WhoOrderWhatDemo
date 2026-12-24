using WhoOrderWhat.Repository.Usage;
using WhoOrderWhat.Shared.Usage;
using WhoOrderWhat.UnitTests.Common;

namespace WhoOrderWhat.UnitTests.Usage;

public class ExtractionUsageRepositoryTests : IClassFixture<PostgresFixture>
{
    private static readonly DateOnly Day = new(2026, 12, 23);
    private readonly PostgresFixture _postgres;

    public ExtractionUsageRepositoryTests(PostgresFixture postgres)
    {
        _postgres = postgres;
    }

    private async Task<UsageLimit?> Reserve(params UsageLimit[] limits)
    {
        await using var context = _postgres.NewContext();
        return await new ExtractionUsageRepository(context).TryReserve(Day, limits);
    }

    private async Task<int> CountOf(string scope)
    {
        await using var context = _postgres.NewContext();
        return await new ExtractionUsageRepository(context).GetCount(Day, scope);
    }

    [PostgresFact]
    public async Task TryReserve_NeverExceedsTheLimit_WhenRequestsArriveTogether()
    {
        var limit = new UsageLimit("together", 5, "full");

        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => Reserve(limit)));

        Assert.Equal(5, results.Count(x => x is null));
        Assert.Equal(5, await CountOf("together"));
    }

    [PostgresFact]
    public async Task TryReserve_CountsNothing_WhenALaterLimitIsReached()
    {
        var visitor = new UsageLimit("visitor", 10, "visitor full");
        var site = new UsageLimit("full-site", 1, "site full");
        Assert.Null(await Reserve(site));

        var reached = await Reserve(visitor, site);

        Assert.Equal("full-site", reached?.Scope);
        Assert.Equal(0, await CountOf("visitor"));
    }
}
