using System.Diagnostics;
using System.Net.Sockets;
using Npgsql;

namespace RepairDesk.Presentation.Infrastructure;

/// <summary>Failure classification and logging. Only the exception type name and SQLSTATE are logged, never messages or connection strings.</summary>
internal static class FailureLog
{
    public static void Write(string context, Exception exception)
    {
        var sqlState = Find<PostgresException>(exception)?.SqlState ?? "-";
        Debug.WriteLine($"[RepairDesk] {context}: {exception.GetType().Name} (SQLSTATE {sqlState})");
    }

    /// <summary>True for failures that mean "the database could not be reached or used" (as opposed to a bug).</summary>
    public static bool IsDatabaseFailure(Exception exception) =>
        Find<NpgsqlException>(exception) is not null
        || Find<SocketException>(exception) is not null
        || Find<TimeoutException>(exception) is not null;

    public static T? Find<T>(Exception exception) where T : Exception
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is T match)
            {
                return match;
            }
        }

        return null;
    }
}
