using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;

namespace RepairDesk.Business;

public static class ServiceSupport
{
    public const string VersionColumn = "xmin";

    public static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    public static DateTime UtcNow(this TimeProvider timeProvider) => timeProvider.GetUtcNow().UtcDateTime;

    public static string Money(decimal value) => value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);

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
