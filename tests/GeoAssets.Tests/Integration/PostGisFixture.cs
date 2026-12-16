using Npgsql;
using Testcontainers.PostgreSql;

namespace GeoAssets.Tests.Integration;

/// <summary>One real PostGIS container per test run (test-strategy: integration tests on real PostGIS).</summary>
public sealed class PostGisFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:17-3.5").Build();

    public string ConnectionString => _container.GetConnectionString();

    /// <summary>A new, empty database in the same container, so a test sees a fresh installation.</summary>
    public async Task<string> CreateEmptyDatabaseAsync()
    {
        var name = "fresh_" + Guid.NewGuid().ToString("N");
        await using (var connection = new NpgsqlConnection(ConnectionString))
        {
            await connection.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
            await create.ExecuteNonQueryAsync();
        }
        return new NpgsqlConnectionStringBuilder(ConnectionString) { Database = name }.ConnectionString;
    }

    /// <summary>The shared database after the app has started on it once (migrated and seeded).</summary>
    public async Task<string> StartedAppDatabaseAsync()
    {
        await _started.WaitAsync();
        try
        {
            if (!_appStarted)
            {
                using var factory = new ApiFactory(ConnectionString);
                factory.CreateClient().Dispose();
                _appStarted = true;
            }
        }
        finally
        {
            _started.Release();
        }
        return ConnectionString;
    }

    private readonly SemaphoreSlim _started = new(1, 1);
    private bool _appStarted;

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public sealed class PostGisCollection : ICollectionFixture<PostGisFixture>
{
    public const string Name = "PostGIS";
}
