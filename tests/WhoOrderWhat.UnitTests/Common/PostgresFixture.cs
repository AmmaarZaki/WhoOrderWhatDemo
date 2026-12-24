using WhoOrderWhat.DataAccess;
using WhoOrderWhat.Shared.Workspaces.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace WhoOrderWhat.UnitTests.Common;

/// <summary>A migrated throwaway database on the docker-compose PostgreSQL, dropped afterwards.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private static readonly string Server =
        Environment.GetEnvironmentVariable("WHOORDERWHAT_TEST_POSTGRES")
        ?? "Host=localhost;Port=5433;Username=postgres;Password=local-dev-only;Timeout=3";

    private readonly string _connectionString =
        $"{Server};Database=whoorderwhat_test_{Guid.NewGuid():N}";

    internal static readonly Lazy<string?> SkipReason = new(() =>
    {
        try
        {
            using var connection = new NpgsqlConnection($"{Server};Database=postgres");
            connection.Open();
            return null;
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            return "PostgreSQL is not running. Start it with: docker compose up -d";
        }
    });

    public AppDbContext NewContext(Guid workspaceId = default) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_connectionString).Options,
            new TestCurrentWorkspace(workspaceId));

    public async Task InitializeAsync()
    {
        if (SkipReason.Value is not null)
            return;
        await using var context = NewContext();
        await context.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        if (SkipReason.Value is not null)
            return;
        await using var context = NewContext();
        await context.Database.EnsureDeletedAsync();
    }
}

/// <summary>A fact that needs real PostgreSQL behaviour, and is skipped when it is not running.</summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        Skip = PostgresFixture.SkipReason.Value;
    }
}
