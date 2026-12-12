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
        await context.SaveTranslatedAsync(cancellationToken);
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
            var pattern = $"%{ServiceSupport.EscapeLike(trimmed)}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.FullName, pattern, "\\") ||
                EF.Functions.ILike(t.Phone, pattern, "\\") ||
                EF.Functions.ILike(t.Specialization, pattern, "\\"));
        }

        var technicians = await query
            .OrderBy(t => t.FullName).ThenBy(t => t.Id)
            .Select(t => new
            {
                t.Id, t.FullName, t.Phone, t.Specialization,
                Version = EF.Property<uint>(t, ServiceSupport.VersionColumn),
            })
            .ToListAsync(cancellationToken);

        var ids = technicians.Select(t => t.Id).ToList();
        var repairs = await context.RepairOrders.AsNoTracking()
            .Where(r => r.TechnicianId != null && ids.Contains(r.TechnicianId.Value))
            .Select(r => new { TechnicianId = r.TechnicianId!.Value, r.Status, r.ReceivedAt, r.CompletedAt })
            .ToListAsync(cancellationToken);
        var byTechnician = repairs.ToLookup(r => r.TechnicianId);

        return technicians.Select(t =>
        {
            var mine = byTechnician[t.Id].ToList();
            var completed = mine.Where(r => r.CompletedAt != null).ToList();
            TimeSpan? average = completed.Count == 0
                ? null
                : TimeSpan.FromTicks((long)completed.Average(r => (r.CompletedAt!.Value - r.ReceivedAt).Ticks));
            return new TechnicianListItem(
                t.Id, t.FullName, t.Phone, t.Specialization,
                mine.Count,
                mine.Count(r => r.Status is not (RepairStatus.Completed or RepairStatus.Delivered or RepairStatus.Cancelled)),
                completed.Count,
                average,
                t.Version);
        }).ToList();
    }

    public async Task<TechnicianDetail> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Technicians.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TechnicianDetail(
                t.Id, t.FullName, t.Phone, t.Specialization,
                context.RepairOrders.Count(r => r.TechnicianId == t.Id),
                EF.Property<uint>(t, ServiceSupport.VersionColumn)))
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
        context.Entry(technician).Property<uint>(ServiceSupport.VersionColumn).OriginalValue = version;
        await context.SaveTranslatedAsync(cancellationToken);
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

        context.Entry(technician).Property<uint>(ServiceSupport.VersionColumn).OriginalValue = version;
        context.Technicians.Remove(technician);
        // A dependent row added after the check is caught by the database restriction, the real guard.
        await context.SaveTranslatedAsync(
            cancellationToken, hasDependents: new BusinessRuleException(Messages.TechnicianHasRepairs, BusinessRuleCode.TechnicianHasRepairs));
    }

}
