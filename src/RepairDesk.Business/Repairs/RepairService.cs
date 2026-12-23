using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>
/// Repair lifecycle: reception, technician assignment, diagnosis, approval, revision, parts, labor, completion, reopening, reapproval and cancellation. Each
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
            repair = RepairOrder.Receive(deviceId, reportedIssue, staffAccountId, timeProvider.UtcNow());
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
        MutateAsync(id, version, repair => repair.AssignTechnician(technicianId, timeProvider.UtcNow()), cancellationToken);

    public Task StartDiagnosisAsync(int id, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.StartDiagnosis(staffAccountId, timeProvider.UtcNow()), cancellationToken);

    public Task RecordDiagnosisAsync(int id, string diagnosis, decimal estimatedCost, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.RecordDiagnosis(diagnosis, estimatedCost, timeProvider.UtcNow()), cancellationToken);

    // Save and send under the same version so another writer cannot replace the displayed quote between steps.
    public Task SendForApprovalAsync(int id, string diagnosis, decimal estimatedCost, int staffAccountId, uint version,
        CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair =>
        {
            var now = timeProvider.UtcNow();
            repair.RecordDiagnosis(diagnosis, estimatedCost, now);
            repair.SendForApproval(staffAccountId, now);
        }, cancellationToken);

    public Task SendForApprovalAsync(int id, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.SendForApproval(staffAccountId, timeProvider.UtcNow()), cancellationToken);

    public Task ApproveAsync(int id, string? note, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.ApproveEstimate(note, staffAccountId, timeProvider.UtcNow()), cancellationToken);

    public Task ReviseAsync(int id, string reason, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.Revise(reason, staffAccountId, timeProvider.UtcNow()), cancellationToken);

    /// <summary>Cancels without returning any part: whatever was consumed stays consumed.</summary>
    public Task CancelAsync(int id, string reason, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        CancelAsync(id, reason, [], staffAccountId, version, cancellationToken);

    /// <summary>Cancels and puts the named quantities of used parts back into stock; the rest stays consumed. All or nothing.</summary>
    public Task CancelAsync(
        int id, string reason, IReadOnlyCollection<PartReturnInput> returns, int staffAccountId, uint version,
        CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, async (context, repair) =>
        {
            var ids = returns.Select(r => r.SparePartId).Distinct().ToList();
            var parts = await context.SpareParts.Where(p => ids.Contains(p.Id)).ToDictionaryAsync(p => p.Id, cancellationToken);
            var lines = returns
                .Select(r => new PartReturn(
                    parts.GetValueOrDefault(r.SparePartId) ?? throw new BusinessRuleException(Messages.PartNotUsed, BusinessRuleCode.PartNotUsed),
                    r.Quantity))
                .ToList();
            repair.Cancel(reason, lines, staffAccountId, timeProvider.UtcNow());
        }, cancellationToken);

    public Task ConsumePartAsync(int id, int sparePartId, int quantity, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, async (context, repair) =>
            repair.ConsumePart(await FindPartAsync(context, sparePartId, cancellationToken), quantity, staffAccountId, timeProvider.UtcNow()),
            cancellationToken);

    public Task ReturnPartAsync(int id, int sparePartId, int quantity, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, async (context, repair) =>
            repair.ReturnPart(await FindPartAsync(context, sparePartId, cancellationToken), quantity, staffAccountId, timeProvider.UtcNow()),
            cancellationToken);

    public Task SetLaborCostAsync(int id, decimal laborCost, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.SetLaborCost(laborCost, timeProvider.UtcNow()), cancellationToken);

    public Task CompleteAsync(int id, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.Complete(staffAccountId, timeProvider.UtcNow()), cancellationToken);

    // Labor and completion under the same version, so a concurrent change to the displayed repair is a conflict.
    public Task CompleteAsync(int id, decimal laborCost, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair =>
        {
            var now = timeProvider.UtcNow();
            repair.SetLaborCost(laborCost, now);
            repair.Complete(staffAccountId, now);
        }, cancellationToken);

    public Task ReopenAsync(int id, string reason, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.Reopen(reason, staffAccountId, timeProvider.UtcNow()), cancellationToken);

    /// <summary>Records a new customer approval when the actual cost exceeds the latest approved amount.</summary>
    public Task ReapproveAsync(int id, decimal amount, string? note, int staffAccountId, uint version, CancellationToken cancellationToken = default) =>
        MutateAsync(id, version, repair => repair.RecordReapproval(amount, note, staffAccountId, timeProvider.UtcNow()), cancellationToken);

    /// <summary>
    /// Newest first. Matches repair number, customer, phone, device or issue.
    /// A completion period [StartUtc, EndUtc) overrides activeOnly so delivered repairs are included.
    /// </summary>
    public async Task<IReadOnlyList<RepairListItem>> ListAsync(
        string? term, bool activeOnly, CancellationToken cancellationToken = default,
        (DateTime StartUtc, DateTime EndUtc)? completedWithin = null)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = context.RepairOrders.AsNoTracking();

        if (completedWithin is { } period)
        {
            query = query.CompletedWithin(period);
        }
        else if (activeOnly)
        {
            query = query.Where(r => r.Status != RepairStatus.Delivered && r.Status != RepairStatus.Cancelled);
        }

        var trimmed = term?.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            var pattern = $"%{ServiceSupport.EscapeLike(trimmed)}%";
            query = query.Where(r =>
                EF.Functions.ILike(r.RepairNumber, pattern, "\\") ||
                EF.Functions.ILike(r.ReportedIssue, pattern, "\\") ||
                EF.Functions.ILike(r.Device.Brand, pattern, "\\") ||
                EF.Functions.ILike(r.Device.Model, pattern, "\\") ||
                (r.Device.SerialNumber != null && EF.Functions.ILike(r.Device.SerialNumber, pattern, "\\")) ||
                context.Customers.Any(c => c.Id == r.Device.CustomerId &&
                    (EF.Functions.ILike(c.FullName, pattern, "\\") || EF.Functions.ILike(c.Phone, pattern, "\\"))));
        }

        return await ListItems(query, context).ToListAsync(cancellationToken);
    }

    internal static IQueryable<RepairListItem> ListItems(IQueryable<RepairOrder> query, RepairDbContext context) =>
        query
            .OrderByDescending(r => r.ReceivedAt).ThenByDescending(r => r.Id)
            .Select(r => new RepairListItem(
                r.Id, r.RepairNumber, r.Status,
                context.Customers.Where(c => c.Id == r.Device.CustomerId).Select(c => c.FullName).Single(),
                r.Device.Brand + " " + r.Device.Model,
                context.Technicians.Where(t => t.Id == r.TechnicianId).Select(t => t.FullName).FirstOrDefault(),
                r.ReportedIssue, r.ReceivedAt, EF.Property<uint>(r, ServiceSupport.VersionColumn)));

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
                r.LaborCost, r.CompletedAt, r.InvoicedAt, r.DeliveredAt,
                Version = EF.Property<uint>(r, ServiceSupport.VersionColumn),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFound();

        var history = await context.RepairStatusHistory.AsNoTracking()
            .Where(h => h.RepairOrderId == id)
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id)
            .Select(h => new RepairHistoryItem(
                h.FromStatus, h.ToStatus, h.ChangedAt, h.Note,
                context.StaffAccounts.Where(s => s.Id == h.StaffAccountId).Select(s => s.DisplayName).Single()))
            .ToListAsync(cancellationToken);

        var approvals = await context.RepairApprovals.AsNoTracking()
            .Where(a => a.RepairOrderId == id)
            .OrderBy(a => a.ApprovedAt).ThenBy(a => a.Id)
            .Select(a => new RepairApprovalItem(
                a.Amount, a.ApprovedAt, a.Note,
                context.StaffAccounts.Where(s => s.Id == a.StaffAccountId).Select(s => s.DisplayName).Single()))
            .ToListAsync(cancellationToken);

        var parts = await context.RepairParts.AsNoTracking()
            .Where(p => p.RepairOrderId == id)
            .OrderBy(p => p.Id)
            .Select(p => new RepairPartItem(
                p.SparePartId, p.SparePart.Name, p.SparePart.Sku, p.QuantityConsumed, p.QuantityReturned, p.UnitSellingPrice))
            .ToListAsync(cancellationToken);

        return new RepairDetail(
            head.Id, head.RepairNumber, head.Status, head.DeviceId, head.DeviceName, head.CustomerName,
            head.TechnicianId, head.TechnicianName, head.ReportedIssue, head.Diagnosis, head.EstimatedCost,
            head.ReceivedAt, head.CancelledAt, head.CancellationReason, head.Version, history, approvals,
            head.LaborCost, head.CompletedAt, head.InvoicedAt, parts, head.DeliveredAt);
    }

    private Task MutateAsync(int id, uint version, Action<RepairOrder> change, CancellationToken cancellationToken) =>
        MutateAsync(id, version, (_, repair) =>
        {
            change(repair);
            return Task.CompletedTask;
        }, cancellationToken);

    private async Task MutateAsync(
        int id, uint version, Func<RepairDbContext, RepairOrder, Task> change, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var repair = await context.RepairOrders
            .Include(r => r.StatusHistory).Include(r => r.Approvals).Include(r => r.Parts)
            .SingleOrDefaultAsync(r => r.Id == id, cancellationToken)
            ?? throw NotFound();

        // The decision was based on the version the user saw. If the row already moved on, report a conflict now:
        // running the entity rule against newer state would misreport it as an invalid transition.
        var token = context.Entry(repair).Property<uint>(ServiceSupport.VersionColumn);
        if (token.CurrentValue != version)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }

        // Still guards the window between this load and the save: a writer committing in between fails the UPDATE.
        token.OriginalValue = version;
        try
        {
            await change(context, repair);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidRepairArgument(ex));
        }
        catch (RepairRuleException ex)
        {
            throw RepairRuleMapping.ToBusinessError(ex);
        }

        await SaveAsync(context, cancellationToken);
    }

    private static async Task<SparePart> FindPartAsync(RepairDbContext context, int sparePartId, CancellationToken cancellationToken) =>
        await context.SpareParts.SingleOrDefaultAsync(p => p.Id == sparePartId, cancellationToken)
        ?? throw new BusinessRuleException(Messages.SparePartNotFound, BusinessRuleCode.NotFound);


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

}
