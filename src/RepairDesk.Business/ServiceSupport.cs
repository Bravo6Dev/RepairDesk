using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Helpers shared by the business services.</summary>
public static class ServiceSupport
{
    /// <summary>PostgreSQL system column used as the optimistic-concurrency token of every versioned row.</summary>
    public const string VersionColumn = "xmin";

    internal static IQueryable<RepairOrder> CompletedWithin(
        this IQueryable<RepairOrder> repairs, (DateTime StartUtc, DateTime EndUtc) period) =>
        repairs.Where(r => r.CompletedAt >= period.StartUtc && r.CompletedAt < period.EndUtc);

    /// <summary>Escapes <c>\</c>, <c>%</c> and <c>_</c> so user text is matched literally by <c>ILIKE ... ESCAPE '\'</c>.</summary>
    public static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    /// <summary>The current instant as a UTC-kinded <see cref="DateTime"/>.</summary>
    public static DateTime UtcNow(this TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;

    /// <summary>Money as shown to the user: three decimals (LYD), invariant culture.</summary>
    public static string Money(decimal value) => value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Saves once and translates the known database failures to Arabic business errors: a stale xmin is a conflict,
    /// a missing parent maps to <paramref name="missingReference"/> and a blocked delete to <paramref name="hasDependents"/>.
    /// </summary>
    public static async Task SaveTranslatedAsync(
        this RepairDbContext context,
        CancellationToken cancellationToken,
        BusinessRuleException? missingReference = null,
        BusinessRuleException? hasDependents = null)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }
        catch (DbUpdateException ex) when (missingReference is not null && ex.IsForeignKeyViolation())
        {
            throw missingReference;
        }
        catch (DbUpdateException ex) when (hasDependents is not null && ex.IsRestrictViolation())
        {
            throw hasDependents;
        }
    }
}
