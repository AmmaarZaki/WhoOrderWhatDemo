using WhoOrderWhat.DataAccess;
using WhoOrderWhat.Shared.Usage;
using WhoOrderWhat.Shared.Usage.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.Repository.Usage;

public class ExtractionUsageRepository : IExtractionUsageRepository
{
    private readonly AppDbContext _appDbContext;

    public ExtractionUsageRepository(AppDbContext appDbContext)
    {
        _appDbContext = appDbContext;
    }

    public async Task<UsageLimit?> TryReserve(DateOnly day, IReadOnlyList<UsageLimit> limits)
    {
        await using var transaction = await _appDbContext.Database.BeginTransactionAsync();

        foreach (var limit in limits)
        {
            // Checking and counting in one statement means simultaneous requests cannot slip past a limit.
            var reserved = limit.PerDay > 0 && await _appDbContext.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO "ExtractionUsage" ("Day", "Scope", "Count")
                 VALUES ({day}, {limit.Scope}, 1)
                 ON CONFLICT ("Day", "Scope") DO UPDATE
                 SET "Count" = "ExtractionUsage"."Count" + 1
                 WHERE "ExtractionUsage"."Count" < {limit.PerDay}
                 """) == 1;

            if (!reserved)
            {
                await transaction.RollbackAsync();
                return limit;
            }
        }

        await transaction.CommitAsync();
        return null;
    }

    public async Task<int> GetCount(DateOnly day, string scope)
    {
        return await _appDbContext.ExtractionUsage
            .Where(x => x.Day == day && x.Scope == scope)
            .Select(x => x.Count)
            .FirstOrDefaultAsync();
    }

    public async Task PurgeBefore(DateOnly day)
    {
        await _appDbContext.ExtractionUsage.Where(x => x.Day < day).ExecuteDeleteAsync();
    }
}
