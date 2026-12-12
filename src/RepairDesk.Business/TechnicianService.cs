using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public class TechnicianService(IDbContextFactory<RepairDbContext> contextFactory)
{
    public async Task<int> CreateAsync(TechnicianInput input, CancellationToken cancellationToken = default)
    {
        Technician technician;
        try
        {
            technician = Technician.Create(input.FullName, input.Phone, input.Specialization);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidTechnicianArgument(ex));
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        context.Technicians.Add(technician);
        await context.SaveChangesAsync(cancellationToken);
        return technician.Id;
    }

    /// <summary>Matches name, phone or specialization; blank returns everyone.</summary>
    public async Task<IReadOnlyList<TechnicianListItem>> ListAsync(string? term, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = context.Technicians.AsNoTracking();

        var trimmed = term?.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            var pattern = $"%{EscapeLike(trimmed)}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.FullName, pattern, "\\") ||
                EF.Functions.ILike(t.Phone, pattern, "\\") ||
                EF.Functions.ILike(t.Specialization, pattern, "\\"));
        }

        return await query
            .OrderBy(t => t.FullName).ThenBy(t => t.Id)
            .Select(t => new TechnicianListItem(
                t.Id, t.FullName, t.Phone, t.Specialization,
                context.RepairOrders.Count(r => r.TechnicianId == t.Id),
                EF.Property<uint>(t, "xmin")))
            .ToListAsync(cancellationToken);
    }

    public async Task<TechnicianDetail> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Technicians.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TechnicianDetail(
                t.Id, t.FullName, t.Phone, t.Specialization,
                context.RepairOrders.Count(r => r.TechnicianId == t.Id),
                EF.Property<uint>(t, "xmin")))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException(Messages.TechnicianNotFound, BusinessRuleCode.NotFound);
    }

    public async Task UpdateAsync(int id, TechnicianInput input, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var technician = await context.Technicians.SingleOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new BusinessRuleException(Messages.TechnicianNotFound, BusinessRuleCode.NotFound);

        try
        {
            technician.Update(input.FullName, input.Phone, input.Specialization);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidTechnicianArgument(ex));
        }

        // The edit was based on the version the user saw; a newer row must not be overwritten.
        context.Entry(technician).Property<uint>("xmin").OriginalValue = version;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }
    }

    /// <summary>A technician with any repair record (past or present) cannot be deleted.</summary>
    public async Task DeleteAsync(int id, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var technician = await context.Technicians.SingleOrDefaultAsync(t => t.Id == id, cancellationToken)
            ?? throw new BusinessRuleException(Messages.TechnicianNotFound, BusinessRuleCode.NotFound);

        if (await context.RepairOrders.AnyAsync(r => r.TechnicianId == id, cancellationToken))
        {
            throw new BusinessRuleException(Messages.TechnicianHasRepairs, BusinessRuleCode.TechnicianHasRepairs);
        }

        context.Entry(technician).Property<uint>("xmin").OriginalValue = version;
        context.Technicians.Remove(technician);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }
        catch (DbUpdateException ex) when (ex.IsRestrictViolation())
        {
            // A repair was assigned after the check above; the database restriction is the real guard.
            throw new BusinessRuleException(Messages.TechnicianHasRepairs, BusinessRuleCode.TechnicianHasRepairs);
        }
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
