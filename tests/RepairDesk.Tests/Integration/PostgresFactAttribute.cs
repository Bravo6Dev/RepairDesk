namespace RepairDesk.Tests.Integration;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (TestDatabase.ServerConnectionString is null)
        {
            Skip = $"Integration test skipped: set the {TestDatabase.EnvironmentVariable} environment variable " +
                   "to a PostgreSQL connection string whose user may CREATE DATABASE (see README).";
        }
    }
}
