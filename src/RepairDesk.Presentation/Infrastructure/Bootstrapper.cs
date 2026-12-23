using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using RepairDesk.Business;
using RepairDesk.DataAccess;

namespace RepairDesk.Presentation.Infrastructure;

internal static class Bootstrapper
{
    public static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddDataAccess(DatabaseConnection.Resolve());
        services.AddBusiness();
        return services.BuildServiceProvider();
    }

    public static async Task MigrateAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        var factory = services.GetRequiredService<IDbContextFactory<RepairDbContext>>();
        await using var context = await factory.CreateDbContextAsync(cancellationToken);
        await context.Database.MigrateAsync(cancellationToken);
    }

    public static string DescribeStartupFailureForConsole(Exception exception)
    {
        FailureLog.Write("seed", exception);
        var message = DescribeStartupFailure(exception);
        return message == Strings.ConnectionMissing ? "connection string not configured (see README step 2)."
            : message == Strings.ConnectionInvalid ? "connection string is invalid."
            : message == Strings.DatabaseUnreachable ? "database unreachable or credentials rejected."
            : message == Strings.MigrationFailed ? "migration failed."
            : "unexpected error (type logged to the debugger output).";
    }

    public static string DescribeStartupFailure(Exception exception)
    {
        FailureLog.Write("startup", exception);

        if (FailureLog.Find<ConnectionNotConfiguredException>(exception) is not null)
        {
            return Strings.ConnectionMissing;
        }

        if (FailureLog.Find<ArgumentException>(exception) is not null)
        {
            return Strings.ConnectionInvalid;
        }

        if (FailureLog.Find<PostgresException>(exception) is { } postgres)
        {
            return postgres.SqlState is { } state && (state.StartsWith("28", StringComparison.Ordinal) || state == "3D000")
                ? Strings.DatabaseUnreachable
                : Strings.MigrationFailed;
        }

        return FailureLog.IsDatabaseFailure(exception) ? Strings.DatabaseUnreachable : Strings.StartupUnexpected;
    }
}
