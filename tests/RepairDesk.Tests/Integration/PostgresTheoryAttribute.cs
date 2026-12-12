namespace RepairDesk.Tests.Integration;

/// <summary>A theory that needs the PostgreSQL test server; skipped with a clear message when it is not configured.</summary>
public sealed class PostgresTheoryAttribute : TheoryAttribute
{
    public PostgresTheoryAttribute()
    {
        if (TestDatabase.ServerConnectionString is null)
        {
            Skip = $"Integration test skipped: set the {TestDatabase.EnvironmentVariable} environment variable " +
                   "to a PostgreSQL connection string whose user may CREATE DATABASE (see README).";
        }
    }
}
