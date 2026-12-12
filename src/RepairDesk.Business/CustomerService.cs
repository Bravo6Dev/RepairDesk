using Microsoft.EntityFrameworkCore;
using Npgsql;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public class CustomerService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    public async Task<int> CreateAsync(CustomerInput input, CancellationToken cancellationToken = default)
    {
        Customer customer;
        try
        {
            customer = Customer.Create(
                input.FullName, input.Phone, input.Email, input.Address, input.Notes, timeProvider.GetUtcNow().UtcDateTime);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidArgument(ex));
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        context.Customers.Add(customer);
        await context.SaveChangesAsync(cancellationToken);
        return customer.Id;
    }

    /// <summary>Matches name, phone or the serial number of any of the customer's devices; blank returns everyone.</summary>
    public async Task<IReadOnlyList<CustomerListItem>> SearchAsync(string? term, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = context.Customers.AsNoTracking();

        var trimmed = term?.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            var pattern = $"%{EscapeLike(trimmed)}%";
            query = query.Where(c =>
                EF.Functions.ILike(c.FullName, pattern, "\\") ||
                EF.Functions.ILike(c.Phone, pattern, "\\") ||
                c.Devices.Any(d => d.SerialNumber != null && EF.Functions.ILike(d.SerialNumber, pattern, "\\")));
        }

        return await query
            .OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new CustomerListItem(c.Id, c.FullName, c.Phone, c.Email, c.Devices.Count, EF.Property<uint>(c, "xmin")))
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerDetail> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var customer = await context.Customers.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id, c.FullName, c.Phone, c.Email, c.Address, c.Notes, c.CreatedAt,
                Version = EF.Property<uint>(c, "xmin"),
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException(Messages.CustomerNotFound, BusinessRuleCode.NotFound);

        var devices = await context.Devices.AsNoTracking()
            .Where(d => d.CustomerId == id)
            .OrderBy(d => d.Id)
            .Select(d => new
            {
                d.Id, d.Type, d.Brand, d.Model, d.SerialNumber, d.Notes,
                Version = EF.Property<uint>(d, "xmin"),
                Repairs = context.RepairOrders
                    .Where(r => r.DeviceId == d.Id)
                    .OrderByDescending(r => r.ReceivedAt).ThenByDescending(r => r.Id)
                    .Select(r => new RepairSummary(r.Id, r.RepairNumber, r.Status, r.ReportedIssue, r.ReceivedAt))
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return new CustomerDetail(
            customer.Id, customer.FullName, customer.Phone, customer.Email, customer.Address, customer.Notes,
            customer.CreatedAt, customer.Version,
            [.. devices.Select(d => new DeviceSummary(d.Id, d.Type, d.Brand, d.Model, d.SerialNumber, d.Notes, d.Version, d.Repairs))]);
    }

    public async Task UpdateAsync(int id, CustomerInput input, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var customer = await context.Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new BusinessRuleException(Messages.CustomerNotFound, BusinessRuleCode.NotFound);

        try
        {
            customer.Update(input.FullName, input.Phone, input.Email, input.Address, input.Notes);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidArgument(ex));
        }

        // The edit was based on the version the user saw; a newer row must not be overwritten.
        context.Entry(customer).Property<uint>("xmin").OriginalValue = version;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }
    }

    /// <summary>A customer with devices cannot be deleted; delete eligible devices explicitly first.</summary>
    public async Task DeleteAsync(int id, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var customer = await context.Customers.SingleOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new BusinessRuleException(Messages.CustomerNotFound, BusinessRuleCode.NotFound);

        if (await context.Devices.AnyAsync(d => d.CustomerId == id, cancellationToken))
        {
            throw new BusinessRuleException(Messages.CustomerHasDevices, BusinessRuleCode.CustomerHasDevices);
        }

        context.Entry(customer).Property<uint>("xmin").OriginalValue = version;
        context.Customers.Remove(customer);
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
            // A device was added after the check above; the database restriction is the real guard.
            throw new BusinessRuleException(Messages.CustomerHasDevices, BusinessRuleCode.CustomerHasDevices);
        }
    }

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
