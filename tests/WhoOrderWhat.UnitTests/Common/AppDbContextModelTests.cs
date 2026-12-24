using WhoOrderWhat.DataAccess;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace WhoOrderWhat.UnitTests.Common;

/// <summary>
/// Guards the tenant-isolation model itself. Every entity reachable from a filtered one must
/// carry a matching query filter, otherwise EF can return rows whose required principal was
/// filtered out (a cross-tenant leak). The warning is promoted to an exception so the model
/// cannot regress silently the way it only shows up as a log line at runtime.
/// </summary>
public class AppDbContextModelTests
{
    [Fact]
    public void Model_HasMatchingQueryFiltersAcrossRequiredNavigations()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Throw(
                CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning))
            .Options;

        using var context = new AppDbContext(options, new TestCurrentWorkspace(Guid.NewGuid()));

        // Touching the model is what triggers validation.
        Assert.NotNull(context.Model);
    }
}
