using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public class DeviceService(IDbContextFactory<RepairDbContext> contextFactory)
{
    public async Task<int> AddAsync(int customerId, DeviceInput input, CancellationToken cancellationToken = default)
    {
        Device device;
        try
        {
            device = Device.Create(customerId, input.Type, input.Brand, input.Model, input.SerialNumber, input.Notes);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidArgument(ex));
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        context.Devices.Add(device);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsForeignKeyViolation())
        {
            throw new BusinessRuleException(Messages.CustomerNotFound, BusinessRuleCode.NotFound);
        }

        return device.Id;
    }

    public async Task<DeviceDetail> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.Devices.AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DeviceDetail(
                d.Id, d.CustomerId, d.Type, d.Brand, d.Model, d.SerialNumber, d.Notes,
                context.RepairOrders.Count(r => r.DeviceId == d.Id),
                EF.Property<uint>(d, ServiceSupport.VersionColumn)))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new BusinessRuleException(Messages.DeviceNotFound, BusinessRuleCode.NotFound);
    }

    public async Task UpdateAsync(int id, DeviceInput input, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var device = await context.Devices.SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new BusinessRuleException(Messages.DeviceNotFound, BusinessRuleCode.NotFound);

        try
        {
            device.Update(input.Type, input.Brand, input.Model, input.SerialNumber, input.Notes);
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidArgument(ex));
        }

        context.Entry(device).Property<uint>(ServiceSupport.VersionColumn).OriginalValue = version;
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException(Messages.ConcurrencyConflict, BusinessRuleCode.ConcurrencyConflict);
        }
    }

    /// <summary>A device with any repair record cannot be deleted: repair history is never destroyed.</summary>
    public async Task DeleteAsync(int id, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var device = await context.Devices.SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new BusinessRuleException(Messages.DeviceNotFound, BusinessRuleCode.NotFound);

        if (await context.RepairOrders.AnyAsync(r => r.DeviceId == id, cancellationToken))
        {
            throw new BusinessRuleException(Messages.DeviceHasRepairs, BusinessRuleCode.DeviceHasRepairs);
        }

        context.Entry(device).Property<uint>(ServiceSupport.VersionColumn).OriginalValue = version;
        context.Devices.Remove(device);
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
            // A repair was received after the check above; the database restriction is the real guard.
            throw new BusinessRuleException(Messages.DeviceHasRepairs, BusinessRuleCode.DeviceHasRepairs);
        }
    }
}
