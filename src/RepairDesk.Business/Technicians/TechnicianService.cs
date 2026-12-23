using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public class TechnicianService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider? timeProvider = null)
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
    public async Task<IReadOnlyList<TechnicianListItem>> ListAsync(string? term, CancellationToken cancellationToken = default) =>
        (await GetWorkloadAsync(term, cancellationToken)).Items;

    /// <summary>Team totals and search results from the same snapshot of assigned work.</summary>
    public async Task<TechnicianWorkload> GetWorkloadAsync(string? term, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var trimmed = term?.Trim();
        var search = !string.IsNullOrEmpty(trimmed);
        var pattern = search ? $"%{ServiceSupport.EscapeLike(trimmed!)}%" : "%";
        var (start, end) = ReportingCalendar.MonthRange((timeProvider ?? TimeProvider.System).UtcNow());

        var team = await context.Technicians.AsNoTracking()
            .OrderBy(t => t.FullName).ThenBy(t => t.Id)
            .Select(t => new
            {
                Matches = !search || EF.Functions.ILike(t.FullName, pattern, "\\") ||
                    EF.Functions.ILike(t.Phone, pattern, "\\") || EF.Functions.ILike(t.Specialization, pattern, "\\"),
                Item = new TechnicianListItem(
                    t.Id, t.FullName, t.Phone, t.Specialization,
                    context.RepairOrders.Count(r => r.TechnicianId == t.Id),
                    context.RepairOrders.Count(r => r.TechnicianId == t.Id &&
                        r.Status != RepairStatus.Completed && r.Status != RepairStatus.Delivered && r.Status != RepairStatus.Cancelled),
                    context.RepairOrders.Count(r => r.TechnicianId == t.Id && r.CompletedAt >= start && r.CompletedAt < end),
                    EF.Property<uint>(t, ServiceSupport.VersionColumn)),
            })
            .ToListAsync(cancellationToken);

        return new TechnicianWorkload(team.Count, team.Sum(t => t.Item.ActiveCount),
            team.Sum(t => t.Item.CompletedThisMonth), team.Where(t => t.Matches).Select(t => t.Item).ToList());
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

    public async Task<TechnicianOverview> GetOverviewAsync(int id, CancellationToken cancellationToken = default)
    {
        var now = (timeProvider ?? TimeProvider.System).UtcNow();
        var today = ReportingCalendar.LocalDate(now);
        var (first, _) = ReportingCalendar.CurrentMonthDates(now);
        var (monthStart, monthEnd) = ReportingCalendar.MonthRange(now);

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var overview = await context.Technicians.AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new
            {
                t.Id, t.FullName, t.Phone, t.Specialization,
                Version = EF.Property<uint>(t, ServiceSupport.VersionColumn),
                Orders = context.RepairOrders.Where(r => r.TechnicianId == t.Id)
                    .OrderByDescending(r => r.ReceivedAt).ThenByDescending(r => r.Id)
                    .Select(r => new
                    {
                        r.CompletedAt,
                        Item = new RepairListItem(
                            r.Id, r.RepairNumber, r.Status,
                            context.Customers.Where(c => c.Id == r.Device.CustomerId).Select(c => c.FullName).Single(),
                            r.Device.Brand + " " + r.Device.Model, t.FullName,
                            r.ReportedIssue, r.ReceivedAt, EF.Property<uint>(r, ServiceSupport.VersionColumn)),
                    }).ToList(),
            }).SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException(Messages.TechnicianNotFound, BusinessRuleCode.NotFound);

        var completionDays = overview.Orders
            .Where(r => r.CompletedAt >= monthStart && r.CompletedAt < monthEnd)
            .Select(r => ReportingCalendar.LocalDate(r.CompletedAt!.Value))
            .ToList();
        var weeks = new List<TechnicianCompletionWeek>();
        for (var start = first; start <= today;)
        {
            var end = start.Day + 6 > today.Day ? today : start.AddDays(6);
            weeks.Add(new(start, end, completionDays.Count(day => day >= start && day <= end)));
            start = end.AddDays(1);
        }

        var orders = overview.Orders.Select(r => r.Item).ToList();
        return new(
            new(overview.Id, overview.FullName, overview.Phone, overview.Specialization, orders.Count, overview.Version),
            orders.Count(r => r.Status is not (RepairStatus.Completed or RepairStatus.Delivered or RepairStatus.Cancelled)),
            completionDays.Count,
            orders.Count(r => r.Status == RepairStatus.AwaitingApproval),
            weeks, orders);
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
