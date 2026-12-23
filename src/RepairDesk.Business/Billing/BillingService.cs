using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public class BillingService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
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
