using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>
/// Invoice creation, payments and delivery. Invoice creation and delivery load and change the repair root (ADR 0001); payments
/// load and change the invoice root, whose <c>PaidAmount</c> is guarded by xmin (ADR 0002). The caller's <c>version</c> is the xmin
/// it saw, so a competing change is a conflict with fresh data, never a blind overwrite or retry.
/// </summary>
public class BillingService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    /// <summary>What the invoice would contain now; does not change anything.</summary>
    public async Task<InvoicePreview> PreviewAsync(int repairId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var head = await context.RepairOrders.AsNoTracking()
            .Where(r => r.Id == repairId)
            .Select(r => new
            {
                r.Id, r.RepairNumber, r.Status, r.LaborCost, r.InvoicedAt,
                Version = EF.Property<uint>(r, ServiceSupport.VersionColumn),
                Latest = r.Approvals.OrderByDescending(a => a.ApprovedAt).ThenByDescending(a => a.Id)
                    .Select(a => (decimal?)a.Amount).FirstOrDefault(),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw RepairNotFound();

        var lines = await context.RepairParts.AsNoTracking()
            .Where(p => p.RepairOrderId == repairId && p.QuantityConsumed - p.QuantityReturned > 0)
            .OrderBy(p => p.Id)
            .Select(p => new InvoiceLineItem(
                p.SparePart.Name, p.SparePart.Sku, p.QuantityConsumed - p.QuantityReturned, p.UnitSellingPrice,
                (p.QuantityConsumed - p.QuantityReturned) * p.UnitSellingPrice))
            .ToListAsync(cancellationToken);

        return new InvoicePreview(head.Id, head.RepairNumber, head.Status, head.Version, head.LaborCost, lines, head.Latest, head.InvoicedAt is not null);
    }

    /// <summary>The repair's invoice, or null when none has been issued yet.</summary>
    public async Task<InvoiceDetail?> GetByRepairAsync(int repairId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var head = await context.Invoices.AsNoTracking()
            .Where(i => i.RepairOrderId == repairId)
            .Select(i => new
            {
                i.Id, i.InvoiceNumber, i.RepairOrderId, RepairNumber = i.RepairOrder.RepairNumber,
                CustomerName = context.Customers.Where(c => c.Id == i.RepairOrder.Device.CustomerId).Select(c => c.FullName).Single(),
                DeviceName = i.RepairOrder.Device.Brand + " " + i.RepairOrder.Device.Model,
                i.LaborAmount, i.Subtotal, i.Discount, i.Total, i.PaidAmount, i.IssuedAt,
                Version = EF.Property<uint>(i, ServiceSupport.VersionColumn),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (head is null)
        {
            return null;
        }

        var lines = await context.InvoiceLines.AsNoTracking()
            .Where(l => l.InvoiceId == head.Id)
            .OrderBy(l => l.Id)
            .Select(l => new InvoiceLineItem(l.PartName, l.Sku, l.Quantity, l.UnitPrice, l.LineTotal))
            .ToListAsync(cancellationToken);

        var payments = await context.Payments.AsNoTracking()
            .Where(p => p.InvoiceId == head.Id)
            .OrderBy(p => p.PaidAt).ThenBy(p => p.Id)
            .Select(p => new InvoicePaymentItem(
                p.Amount, p.PaidAt, context.StaffAccounts.Where(s => s.Id == p.StaffAccountId).Select(s => s.DisplayName).Single()))
            .ToListAsync(cancellationToken);

        return new InvoiceDetail(
            head.Id, head.InvoiceNumber, head.RepairOrderId, head.RepairNumber, head.CustomerName, head.DeviceName,
            head.LaborAmount, head.Subtotal, head.Discount, head.Total, head.PaidAmount, head.IssuedAt, head.Version, lines, payments);
    }

    /// <summary>
    /// Finalizes the invoice of a Completed repair with an optional discount; refused unless the latest approval covers the
    /// cost after discount. Marks the repair invoiced in the same save, so it conflicts with every other change to that repair.
    /// </summary>
    public async Task<int> CreateInvoiceAsync(int repairId, decimal discount, uint repairVersion, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var repair = await LoadRepairAsync(context, repairId, repairVersion, cancellationToken);
        Invoice invoice;
        try
        {
            invoice = Invoice.Create(repair, discount, timeProvider.UtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidBillingArgument(ex));
        }
        catch (RepairRuleException ex)
        {
            throw RepairRuleMapping.ToBusinessError(ex);
        }

        context.Invoices.Add(invoice);
        await SaveAsync(context, cancellationToken);
        return invoice.Id;
    }

    /// <summary>Collects a payment that does not exceed the outstanding balance; <paramref name="invoiceVersion"/> is the xmin the user saw.</summary>
    public async Task RecordPaymentAsync(
        int invoiceId, decimal amount, int staffAccountId, uint invoiceVersion, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var invoice = await context.Invoices.Include(i => i.Payments).SingleOrDefaultAsync(i => i.Id == invoiceId, cancellationToken)
            ?? throw new BusinessRuleException(Messages.InvoiceNotFound, BusinessRuleCode.NotFound);

        var token = context.Entry(invoice).Property<uint>(ServiceSupport.VersionColumn);
        if (token.CurrentValue != invoiceVersion)
        {
            throw Conflict();
        }

        token.OriginalValue = invoiceVersion;
        try
        {
            invoice.RecordPayment(amount, staffAccountId, timeProvider.UtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidBillingArgument(ex));
        }
        catch (RepairRuleException ex)
        {
            throw RepairRuleMapping.ToBusinessError(ex);
        }

        await SaveAsync(context, cancellationToken);
    }

    /// <summary>
    /// Hands the device back once the invoice exists and is paid in full. Changes the repair and touches the invoice, so a payment
    /// or reopening racing with it conflicts instead of slipping through.
    /// </summary>
    public async Task DeliverAsync(int repairId, int staffAccountId, uint repairVersion, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var repair = await LoadRepairAsync(context, repairId, repairVersion, cancellationToken);
        var invoice = await context.Invoices.SingleOrDefaultAsync(i => i.RepairOrderId == repairId, cancellationToken);
        try
        {
            repair.Deliver(invoice, staffAccountId, timeProvider.UtcNow());
        }
        catch (RepairRuleException ex)
        {
            throw RepairRuleMapping.ToBusinessError(ex);
        }

        await SaveAsync(context, cancellationToken);
    }

    private static async Task<RepairOrder> LoadRepairAsync(
        RepairDbContext context, int repairId, uint version, CancellationToken cancellationToken)
    {
        var repair = await context.RepairOrders
            .Include(r => r.StatusHistory).Include(r => r.Approvals).Include(r => r.Parts).ThenInclude(p => p.SparePart)
            .SingleOrDefaultAsync(r => r.Id == repairId, cancellationToken)
            ?? throw RepairNotFound();

        // Report a stale version as a conflict before running the entity rules against newer state.
        var token = context.Entry(repair).Property<uint>(ServiceSupport.VersionColumn);
        if (token.CurrentValue != version)
        {
            throw Conflict();
        }

        token.OriginalValue = version;
        return repair;
    }


    private static BusinessRuleException RepairNotFound() => new(Messages.RepairNotFound, BusinessRuleCode.NotFound);

    private static BusinessRuleException Conflict() => new(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);

    /// <summary>Saves once and maps the known database failures to Arabic business errors.</summary>
    private static async Task SaveAsync(RepairDbContext context, CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict();
        }
        catch (DbUpdateException ex) when (
            ex.IsUniqueViolation(ConstraintNames.InvoiceOnePerRepair) || ex.IsUniqueViolation(ConstraintNames.InvoiceNumberUnique))
        {
            throw new BusinessRuleException(Messages.RepairAlreadyInvoiced, BusinessRuleCode.RepairAlreadyInvoiced);
        }
    }
}
