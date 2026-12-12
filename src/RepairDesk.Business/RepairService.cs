using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>
/// Repair lifecycle: reception, technician assignment, diagnosis, approval, revision and cancellation. Each
/// operation loads the repair root, calls an entity method and saves once (ADR 0001); the caller's
/// <c>version</c> is the xmin it saw, so a competing change is a conflict, never a blind overwrite.
/// </summary>
public class RepairService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    public async Task<int> ReceiveAsync(int deviceId, string reportedIssue, int staffAccountId, CancellationToken cancellationToken = default)
    {
        RepairOrder repair;
        try
        {
            repair = RepairOrder.Receive(deviceId, reportedIssue, staffAccountId, Now());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidRepairArgument(ex));
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        context.RepairOrders.Add(repair);
        await SaveAsync(context, cancellationToken);
        return repair.Id;
    }

    public Task AssignTechnicianAsync(int id, int technicianId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.AssignTechnician(technicianId, Now()), cancellationToken);

    public Task StartDiagnosisAsync(int id, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.StartDiagnosis(staffAccountId, Now()), cancellationToken);

    public Task RecordDiagnosisAsync(int id, string diagnosis, decimal estimatedCost, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.RecordDiagnosis(diagnosis, estimatedCost, Now()), cancellationToken);

    public Task SendForApprovalAsync(int id, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.SendForApproval(staffAccountId, Now()), cancellationToken);

    public Task ApproveAsync(int id, decimal amount, string? note, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.ApproveEstimate(amount, note, staffAccountId, Now()), cancellationToken);

    public Task ReviseAsync(int id, string reason, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.Revise(reason, staffAccountId, Now()), cancellationToken);

    public Task CancelAsync(int id, string reason, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.Cancel(reason, staffAccountId, Now()), cancellationToken);

    /// <summary>Newest first. Matches repair number, customer, phone, device or issue; blank returns everything.</summary>
    public async Task<IReadOnlyList<RepairListItem>> ListAsync(string? term, bool activeOnly, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = context.RepairOrders.AsNoTracking();

        if (activeOnly)
        {
            query = query.Where(r => r.Status != RepairStatus.Delivered && r.Status != RepairStatus.Cancelled);
        }

        var trimmed = term?.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            var pattern = $"%{EscapeLike(trimmed)}%";
            query = query.Where(r =>
                EF.Functions.ILike(r.RepairNumber, pattern, "\\") ||
                EF.Functions.ILike(r.ReportedIssue, pattern, "\\") ||
                EF.Functions.ILike(r.Device.Brand, pattern, "\\") ||
                EF.Functions.ILike(r.Device.Model, pattern, "\\") ||
                (r.Device.SerialNumber != null && EF.Functions.ILike(r.Device.SerialNumber, pattern, "\\")) ||
                context.Customers.Any(c => c.Id == r.Device.CustomerId &&
                    (EF.Functions.ILike(c.FullName, pattern, "\\") || EF.Functions.ILike(c.Phone, pattern, "\\"))));
        }

        return await query
            .OrderByDescending(r => r.ReceivedAt).ThenByDescending(r => r.Id)
            .Select(r => new RepairListItem(
                r.Id, r.RepairNumber, r.Status,
                context.Customers.Where(c => c.Id == r.Device.CustomerId).Select(c => c.FullName).Single(),
                r.Device.Brand + " " + r.Device.Model,
                context.Technicians.Where(t => t.Id == r.TechnicianId).Select(t => t.FullName).FirstOrDefault(),
                r.ReportedIssue, r.ReceivedAt, EF.Property<uint>(r, "xmin")))
            .ToListAsync(cancellationToken);
    }

    public async Task<RepairDetail> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var head = await context.RepairOrders.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new
            {
                r.Id, r.RepairNumber, r.Status, r.DeviceId,
                DeviceName = r.Device.Brand + " " + r.Device.Model,
                CustomerName = context.Customers.Where(c => c.Id == r.Device.CustomerId).Select(c => c.FullName).Single(),
                r.TechnicianId,
                TechnicianName = context.Technicians.Where(t => t.Id == r.TechnicianId).Select(t => t.FullName).FirstOrDefault(),
                r.ReportedIssue, r.Diagnosis, r.EstimatedCost, r.ReceivedAt, r.CancelledAt, r.CancellationReason,
                Version = EF.Property<uint>(r, "xmin"),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFound();

        var history = await context.RepairStatusHistory.AsNoTracking()
            .Where(h => h.RepairOrderId == id)
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
            .Select(h => new RepairHistoryItem(
                h.FromStatus, h.ToStatus, h.ChangedAt, h.Note,
                context.StaffAccounts.Where(s => s.Id == h.StaffAccountId).Select(s => s.Username).Single()))
            .ToListAsync(cancellationToken);

        var approvals = await context.RepairApprovals.AsNoTracking()
            .Where(a => a.RepairOrderId == id)
            .OrderBy(a => a.ApprovedAt).ThenBy(a => a.Id)
            .Select(a => new RepairApprovalItem(
                a.Amount, a.ApprovedAt, a.Note,
                context.StaffAccounts.Where(s => s.Id == a.StaffAccountId).Select(s => s.Username).Single()))
            .ToListAsync(cancellationToken);

        return new RepairDetail(
            head.Id, head.RepairNumber, head.Status, head.DeviceId, head.DeviceName, head.CustomerName,
            head.TechnicianId, head.TechnicianName, head.ReportedIssue, head.Diagnosis, head.EstimatedCost,
            head.ReceivedAt, head.CancelledAt, head.CancellationReason, head.Version, history, approvals);
    }

    private async Task MutateAsync(int id, uint version, Action<RepairOrder> change, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var repair = await context.RepairOrders
            .Include(r => r.StatusHistory).Include(r => r.Approvals)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw NotFound();

        // The decision was based on the version the user saw. If the row already moved on, report a conflict now:
        // running the entity rule against newer state would misreport it as an invalid transition.
        var token = context.Entry(repair).Property<uint>("xmin");
        if (token.CurrentValue != version)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }

        // Still guards the window between this load and the save: a writer committing in between fails the UPDATE.
        token.OriginalValue = version;
        try
        {
            change(repair);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidRepairArgument(ex));
        }
        catch (RepairRuleException ex)
        {
            throw ex.Rule switch
            {
                RepairRule.DiagnosisRequired => new BusinessRuleException(Messages.DiagnosisRequired, BusinessRuleCode.DiagnosisRequired),
                RepairRule.TechnicianRequired => new BusinessRuleException(Messages.TechnicianRequired, BusinessRuleCode.TechnicianRequired),
                _ => new BusinessRuleException(Messages.InvalidRepairTransition, BusinessRuleCode.InvalidRepairTransition),
            };
        }

        await SaveAsync(context, cancellationToken);
    }

    private DateTime Now() => timeProvider.GetUtcNow().UtcDateTime;

    private static BusinessRuleException NotFound() => new(Messages.RepairNotFound, BusinessRuleCode.NotFound);

    /// <summary>Saves once and maps the known database failures to Arabic business errors.</summary>
    private static async Task SaveAsync(RepairDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(ConstraintNames.RepairOneActivePerDevice))
        {
            throw new BusinessRuleException(Messages.DeviceHasActiveRepair, BusinessRuleCode.DeviceHasActiveRepair);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            // The device or technician was deleted after the user picked it.
            throw new BusinessRuleException(Messages.RepairReferenceMissing, BusinessRuleCode.NotFound);
        }
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
