using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace RepairDesk.DataAccess;

public static class DbUpdateExceptionExtensions
{
    /// <summary>True when the failure is a PostgreSQL unique violation on the named constraint or index.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception, string constraintName) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        } pg && pg.ConstraintName == constraintName;
}
