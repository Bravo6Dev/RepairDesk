using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using RepairDesk.Business;
using RepairDesk.DataAccess;

namespace RepairDesk.Presentation.Infrastructure;

/// <summary>Composition root: builds the service provider and applies pending migrations.</summary>
internal static class Bootstrapper
{
    /// <summary>Builds the provider (throws <see cref="InvalidOperationException"/> if the connection is not configured).</summary>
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

    /// <summary>English, fixed-text counterpart of <see cref="DescribeStartupFailure"/> for the console seed command.</summary>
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

    /// <summary>Maps a startup failure to a fixed Arabic explanation and logs its type. Never shows exception text.</summary>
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
            // 28xxx: invalid authorization (bad user/password); 3D000: database does not exist.
            return postgres.SqlState is { } state && (state.StartsWith("28", StringComparison.Ordinal) || state == "3D000")
                ? Strings.DatabaseUnreachable
                : Strings.MigrationFailed;
        }

        return FailureLog.IsDatabaseFailure(exception) ? Strings.DatabaseUnreachable : Strings.StartupUnexpected;
    }
}
