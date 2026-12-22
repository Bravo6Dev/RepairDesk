using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using RepairDesk.DataAccess;

namespace RepairDesk.Tests.Integration;

/// <summary>A uniquely named database on the test PostgreSQL server, dropped on dispose.</summary>
public sealed class TestDatabase : IAsyncDisposable
{
    public const string EnvironmentVariable = "REPAIRDESK_TEST_CONNECTION";

    private readonly string _adminConnectionString;

    private TestDatabase(string adminConnectionString, string name, string connectionString)
    {
        _adminConnectionString = adminConnectionString;
        Name = name;
        ConnectionString = connectionString;
    }

    public string Name { get; }
    public string ConnectionString { get; }

    public const string NamePrefix = "repairdesk_test_";

    /// <summary>
    /// Refuses a test connection that targets the application database (explicitly, or by defaulting to it).
    /// <paramref name="applicationConnectionString"/> is null when no application connection is configured.
    /// </summary>
    public static void EnsureNotApplicationDatabase(string testConnectionString, string? applicationConnectionString)
    {
        if (string.IsNullOrWhiteSpace(applicationConnectionString))
        {
            return;
        }

        var test = EffectiveDatabase(testConnectionString);
        var app = EffectiveDatabase(applicationConnectionString);
        if (string.Equals(test, app, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"{EnvironmentVariable} targets the application database '{app}'. " +
                "Point it at a different database (for example 'postgres'); tests create and drop their own databases.");
        }

        static string EffectiveDatabase(string connectionString)
        {
            var builder = new NpgsqlConnectionStringBuilder(connectionString);
            return !string.IsNullOrEmpty(builder.Database) ? builder.Database : builder.Username ?? string.Empty;
        }
    }

    private static string? TryResolveApplicationConnection()
    {
        try
        {
            return DatabaseConnection.Resolve();
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    public static string? ServerConnectionString =>
        Environment.GetEnvironmentVariable(EnvironmentVariable) is { Length: > 0 } value ? value : null;

    public static async Task<TestDatabase> CreateAsync(bool migrate)
    {
        var server = ServerConnectionString
            ?? throw new InvalidOperationException($"{EnvironmentVariable} is not set.");

        EnsureNotApplicationDatabase(server, TryResolveApplicationConnection());

        var name = $"{NamePrefix}{Guid.NewGuid():N}";
        await using (var admin = new NpgsqlConnection(server))
        {
            await admin.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", admin);
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(server) { Database = name }.ConnectionString;
        var database = new TestDatabase(server, name, connectionString);
        if (migrate)
        {
            await using var context = database.CreateContext();
            await context.Database.MigrateAsync();
        }

        return database;
    }

    public RepairDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<RepairDbContext>().UseNpgsql(ConnectionString).Options);

    public IDbContextFactory<RepairDbContext> CreateContextFactory(params IInterceptor[] interceptors) =>
        new Factory(new DbContextOptionsBuilder<RepairDbContext>().UseNpgsql(ConnectionString)
            .AddInterceptors(interceptors).Options);

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (!Name.StartsWith(NamePrefix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Refusing to drop '{Name}': not a test database.");
        }

        NpgsqlConnection.ClearAllPools();
        await using var admin = new NpgsqlConnection(_adminConnectionString);
        await admin.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{Name}\" WITH (FORCE)", admin);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class Factory(DbContextOptions<RepairDbContext> options) : IDbContextFactory<RepairDbContext>
    {
        public RepairDbContext CreateDbContext() => new(options);
    }
}
