using WhoOrderWhat.Shared.Workspaces.Interfaces.Services;

namespace WhoOrderWhat.WebApi.Infrastructure;

// Deletes workspaces nobody has used for a day. Runs at startup too, because the host may have
// been scaled to zero for longer than the interval.
public class WorkspacePurgeService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WorkspacePurgeService> _logger;

    public WorkspacePurgeService(IServiceScopeFactory scopeFactory, ILogger<WorkspacePurgeService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        try
        {
            do
            {
                await Purge();
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // Host is shutting down.
        }
    }

    private async Task Purge()
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var purged = await scope.ServiceProvider.GetRequiredService<IWorkspaceService>().PurgeExpiredWorkspaces();

            if (purged > 0)
            {
                _logger.LogInformation("Purged {Count} idle workspace(s).", purged);
            }
        }
        catch (Exception exception)
        {
            // A failed purge must not stop the app; the next run catches up.
            _logger.LogError(exception, "Workspace purge failed; will retry on the next run.");
        }
    }
}
