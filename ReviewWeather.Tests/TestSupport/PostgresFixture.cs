using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewWeather.Infrastructure;
using Testcontainers.PostgreSql;

namespace ReviewWeather.Tests.TestSupport;

/// <summary>
/// Starts one temporary PostgreSQL container for a test class and removes it afterwards.
/// Docker must be running. Your own development database is never touched.
/// </summary>
public class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17").Build();

    public Task InitializeAsync() => container.StartAsync();

    public Task DisposeAsync() => container.DisposeAsync().AsTask();

    /// <summary>Creates an empty database with all migrations applied, so tests can't affect each other.</summary>
    public async Task<TestDatabase> CreateDatabaseAsync()
    {
        var connectionString = new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}"
        }.ConnectionString;

        var database = new TestDatabase(connectionString);

        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();

        return database;
    }
}

public class TestDatabase(string connectionString)
{
    /// <summary>
    /// A new context remembers nothing from earlier work, so it reads what is really in the database.
    /// </summary>
    public ReviewWeatherDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ReviewWeatherDbContext>().UseNpgsql(connectionString).Options);
}
