namespace RepairDesk.DataAccess;

/// <summary>No database connection string is configured (environment variable or user-secrets).</summary>
public sealed class ConnectionNotConfiguredException(string message) : InvalidOperationException(message)
{
}
