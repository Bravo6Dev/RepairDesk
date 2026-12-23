using Microsoft.EntityFrameworkCore;
using RepairDesk.DataAccess;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>
/// Spare parts and their stock movements. Quantity is stored and only changed together with a movement row,
/// guarded by xmin: a competing writer gets a conflict message, never a blind retry (ADR 0002).
/// </summary>
public class InventoryService(IDbContextFactory<RepairDbContext> contextFactory, TimeProvider timeProvider)
{
    public async Task<int> CreateAsync(
        SparePartInput input, int openingQuantity, int staffAccountId, CancellationToken cancellationToken = default)
    {
        SparePart part;
        try
        {
            part = SparePart.Create(
                input.Name, input.Sku, input.Category, input.PurchasePrice, input.SellingPrice,
                input.MinStock, openingQuantity, staffAccountId, timeProvider.UtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidSparePartArgument(ex));
        }

        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        context.SpareParts.Add(part);
        await SaveAsync(context, cancellationToken);
        return part.Id;
    }

    /// <summary>Matches name, SKU or category; blank returns everything. <paramref name="lowStockOnly"/> keeps parts at or below their threshold.</summary>
    public async Task<IReadOnlyList<SparePartListItem>> ListAsync(
        string? term, bool lowStockOnly, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = Search(context.SpareParts.AsNoTracking(), term);
        if (lowStockOnly)
            query = query.Where(p => p.Quantity <= p.MinStock);

        return await ReadItemsAsync(query, cancellationToken);
    }

    public async Task<InventoryOverview> GetOverviewAsync(
        string? term, InventoryFilter filter, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        // Use the same stock snapshot for the catalog totals and the filtered rows.
        await using var transaction = await context.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);
        var parts = context.SpareParts.AsNoTracking();
        var summary = await parts.GroupBy(_ => 1)
            .Select(g => new InventorySummary(g.Count(), g.Sum(p => p.Quantity * p.PurchasePrice),
                g.Count(p => p.Quantity > 0 && p.Quantity <= p.MinStock), g.Count(p => p.Quantity == 0)))
            .SingleOrDefaultAsync(cancellationToken) ?? new InventorySummary(0, 0m, 0, 0);

        var query = Search(parts, term);
        query = filter switch
        {
            InventoryFilter.All => query,
            InventoryFilter.Low => query.Where(p => p.Quantity > 0 && p.Quantity <= p.MinStock),
            InventoryFilter.OutOfStock => query.Where(p => p.Quantity == 0),
            InventoryFilter.Available => query.Where(p => p.Quantity > p.MinStock),
            _ => throw new ArgumentOutOfRangeException(nameof(filter)),
        };
        var items = await ReadItemsAsync(query, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new InventoryOverview(items, summary);
    }

    private static IQueryable<SparePart> Search(IQueryable<SparePart> query, string? term)
    {
        var trimmed = term?.Trim();
        if (!string.IsNullOrEmpty(trimmed))
        {
            var pattern = $"%{ServiceSupport.EscapeLike(trimmed)}%";
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, pattern, "\\") ||
                EF.Functions.ILike(p.Sku, pattern, "\\") ||
                EF.Functions.ILike(p.Category, pattern, "\\"));
        }

        return query;
    }

    private static Task<List<SparePartListItem>> ReadItemsAsync(
        IQueryable<SparePart> query, CancellationToken cancellationToken) => query
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new SparePartListItem(
                p.Id, p.Name, p.Sku, p.Category, p.PurchasePrice, p.SellingPrice,
                p.Quantity, p.MinStock, p.Quantity <= p.MinStock, EF.Property<uint>(p, ServiceSupport.VersionColumn)))
            .ToListAsync(cancellationToken);

    public async Task<SparePartDetail> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await context.SpareParts.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new SparePartDetail(
                p.Id, p.Name, p.Sku, p.Category, p.PurchasePrice, p.SellingPrice,
                p.Quantity, p.MinStock, p.Quantity <= p.MinStock, EF.Property<uint>(p, ServiceSupport.VersionColumn)))
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw NotFound();
    }

    /// <summary>Newest first. Fails with not-found when the part does not exist.</summary>
    public async Task<IReadOnlyList<StockMovementItem>> ListMovementsAsync(int sparePartId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        if (!await context.SpareParts.AnyAsync(p => p.Id == sparePartId, cancellationToken))
        {
            throw NotFound();
        }

        return await context.StockMovements.AsNoTracking()
            .Where(m => m.SparePartId == sparePartId)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Select(m => new StockMovementItem(
                m.Id, m.Type, m.QuantityDelta, m.Reason,
                context.StaffAccounts.Where(s => s.Id == m.StaffAccountId).Select(s => s.DisplayName).Single(),
                m.CreatedAt,
                context.RepairOrders.Where(r => r.Id == m.RepairOrderId).Select(r => r.RepairNumber).FirstOrDefault()))
            .ToListAsync(cancellationToken);
    }

    public async Task UpdateDetailsAsync(int id, SparePartInput input, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var part = await FindAsync(context, id, cancellationToken);

        try
        {
            part.UpdateDetails(input.Name, input.Sku, input.Category, input.PurchasePrice, input.SellingPrice, input.MinStock, timeProvider.UtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidSparePartArgument(ex));
        }

        // The edit was based on the version the user saw; a newer row must not be overwritten.
        context.Entry(part).Property<uint>(ServiceSupport.VersionColumn).OriginalValue = version;
        await SaveAsync(context, cancellationToken);
    }

    public async Task StockInAsync(int id, int quantity, string? reason, int staffAccountId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var part = await FindAsync(context, id, cancellationToken);

        try
        {
            part.StockIn(quantity, reason, staffAccountId, timeProvider.UtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidSparePartArgument(ex));
        }

        await SaveAsync(context, cancellationToken);
    }

    /// <summary>A signed correction with a mandatory reason. Taking more than is in stock is refused.</summary>
    public async Task AdjustAsync(int id, int delta, string reason, int staffAccountId, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var part = await FindAsync(context, id, cancellationToken);

        if (delta < 0 && (long)part.Quantity + delta < 0)
        {
            throw new BusinessRuleException(Messages.InsufficientStock, BusinessRuleCode.InsufficientStock);
        }

        try
        {
            part.Adjust(delta, reason, staffAccountId, timeProvider.UtcNow());
        }
        catch (ArgumentException ex)
        {
            throw new BusinessRuleException(Messages.ForInvalidSparePartArgument(ex));
        }

        await SaveAsync(context, cancellationToken);
    }

    /// <summary>A part with any movement (including its opening balance) is history and cannot be deleted.</summary>
    public async Task DeleteAsync(int id, uint version, CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var part = await FindAsync(context, id, cancellationToken);

        if (await context.StockMovements.AnyAsync(m => m.SparePartId == id, cancellationToken))
        {
            throw new BusinessRuleException(Messages.SparePartHasMovements, BusinessRuleCode.SparePartHasMovements);
        }

        context.Entry(part).Property<uint>(ServiceSupport.VersionColumn).OriginalValue = version;
        context.SpareParts.Remove(part);
        await SaveAsync(context, cancellationToken);
    }


    private static BusinessRuleException NotFound() =>
        new(Messages.SparePartNotFound, BusinessRuleCode.NotFound);

    private static async Task<SparePart> FindAsync(RepairDbContext context, int id, CancellationToken cancellationToken) =>
        await context.SpareParts.SingleOrDefaultAsync(p => p.Id == id, cancellationToken) ?? throw NotFound();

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
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(ConstraintNames.SparePartSkuUnique))
        {
            throw new BusinessRuleException(Messages.SkuAlreadyExists, BusinessRuleCode.SkuAlreadyExists);
        }
        catch (DbUpdateException ex) when (ex.IsRestrictViolation())
        {
            throw new BusinessRuleException(Messages.SparePartHasMovements, BusinessRuleCode.SparePartHasMovements);
        }
    }

}
