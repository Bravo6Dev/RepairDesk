using Microsoft.Extensions.Configuration;

namespace RepairDesk.DataAccess;

public static class DatabaseConnection
{
    public const string EnvironmentVariable = "REPAIRDESK_CONNECTION";
    public const string SecretKey = "ConnectionStrings:RepairDesk";

    public static string Resolve()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(DatabaseConnection).Assembly, optional: true)
            .Build();

        var fromEnvironment = Environment.GetEnvironmentVariable(EnvironmentVariable);
        var connectionString = !string.IsNullOrWhiteSpace(fromEnvironment)
            ? fromEnvironment
            : configuration[SecretKey];

        return string.IsNullOrWhiteSpace(connectionString)
            ? throw new ConnectionNotConfiguredException(
                $"No connection string. Set the {EnvironmentVariable} environment variable or the user-secret '{SecretKey}' (see README).")
            : connectionString;
    }
}
