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

    /// <summary>True when a row references a parent that does not exist.</summary>
    public static bool IsForeignKeyViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };

    /// <summary>True when a DELETE was blocked by an <c>ON DELETE RESTRICT</c> foreign key (dependent rows exist).</summary>
    public static bool IsRestrictViolation(this DbUpdateException exception) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.RestrictViolation };
}
