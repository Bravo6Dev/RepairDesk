using Microsoft.EntityFrameworkCore;
using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Integration;

[Collection(PostgresCollection.Name)]
public class InventoryServiceTests(PostgresFixture fixture) : IAsyncLifetime
{
    private int _staffId;

    public async Task InitializeAsync()
    {
        if (TestDatabase.ServerConnectionString is null)
        {
            return;
        }

        await fixture.ResetAsync();
        await using var context = fixture.RequireDatabase().CreateContext();
        var staff = StaffAccount.Create("Admin", "0910000001", "secret1", DateTime.UtcNow);
        context.StaffAccounts.Add(staff);
        await context.SaveChangesAsync();
        _staffId = staff.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    private InventoryService CreateService() => new(fixture.RequireDatabase().CreateContextFactory(), TimeProvider.System);

    private static SparePartInput Input(
        string name = "قرص SSD", string sku = "SSD-1", string category = "تخزين",
        decimal purchase = 100.5m, decimal selling = 150m, int minStock = 2) =>
        new(name, sku, category, purchase, selling, minStock);

    private async Task<(int Quantity, int MovementSum, int MovementCount)> StoredVersusMovementsAsync(int id)
    {
        await using var context = fixture.RequireDatabase().CreateContext();
        var quantity = await context.SpareParts.Where(p => p.Id == id).Select(p => p.Quantity).SingleAsync();
        var deltas = await context.StockMovements.Where(m => m.SparePartId == id).Select(m => m.QuantityDelta).ToListAsync();
        return (quantity, deltas.Sum(), deltas.Count);
    }

    [PostgresFact]
    public async Task Get_ShowsStockValuesAtCurrentPricesAndSignedUnitDifference()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 8, _staffId);
        var part = await service.GetAsync(id);
        Assert.Equal((804m, 1200m, 49.5m), (part.PurchaseValue, part.PotentialSellingValue, part.UnitPriceDifference));

        await service.UpdateDetailsAsync(id, Input(selling: 90.125m), part.Version);
        await service.StockInAsync(id, 2, null, _staffId);

        part = await service.GetAsync(id);
        Assert.Equal((1005m, 901.25m, -10.375m), (part.PurchaseValue, part.PotentialSellingValue, part.UnitPriceDifference));
    }

    [PostgresFact]
    public async Task Create_StoresThePart_AndRecordsTheOpeningBalanceAsAMovement()
    {
        var service = CreateService();

        var id = await service.CreateAsync(Input(sku: " ssd-9 "), openingQuantity: 8, _staffId);

        var detail = await service.GetAsync(id);
        Assert.Equal("SSD-9", detail.Sku);
        Assert.Equal(8, detail.Quantity);
        var movement = Assert.Single(await service.ListMovementsAsync(id));
        Assert.Equal(StockMovementType.StockIn, movement.Type);
        Assert.Equal(8, movement.QuantityDelta);
        Assert.Equal(StockMovement.OpeningBalanceReason, movement.Reason);
        Assert.Equal("Admin", movement.StaffDisplayName);
        Assert.Equal((8, 8, 1), await StoredVersusMovementsAsync(id));
    }

    [PostgresFact]
    public async Task Create_WithZeroOpening_HasNoMovement()
    {
        var service = CreateService();

        var id = await service.CreateAsync(Input(), 0, _staffId);

        Assert.Empty(await service.ListMovementsAsync(id));
    }

    [PostgresFact]
    public async Task Create_WithADuplicateSku_IsRejectedInArabic_IgnoringCase()
    {
        var service = CreateService();
        await service.CreateAsync(Input(sku: "ABC"), 1, _staffId);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(Input(sku: "abc"), 1, _staffId));

        Assert.Equal(BusinessRuleCode.SkuAlreadyExists, ex.Code);
        Assert.Single(await service.ListAsync(null, lowStockOnly: false));
    }

    [PostgresTheory]
    [InlineData("", "S", "c", 1, 2, "اسم القطعة")]
    [InlineData("n", " ", "c", 1, 2, "رمز SKU")]
    [InlineData("n", "S", "", 1, 2, "الفئة")]
    [InlineData("n", "S", "c", -1, 2, "سعر الشراء")]
    [InlineData("n", "S", "c", 1, 2.0005, "سعر البيع")]
    public async Task Create_ReportsInvalidFields_InArabic(string name, string sku, string category, double purchase, double selling, string fragment)
    {
        var input = new SparePartInput(name, sku, category, (decimal)purchase, (decimal)selling, 1);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(input, 0, _staffId));

        Assert.Contains(fragment, ex.Message);
        Assert.Empty(await CreateService().ListAsync(null, false));
    }

    [PostgresFact]
    public async Task Create_WithANegativeOpeningQuantity_IsRejected()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(Input(), -1, _staffId));

        Assert.Contains("الكمية", ex.Message);
    }

    [PostgresFact]
    public async Task List_FiltersBySkuNameOrCategory_AndLowStock_OrderedByName()
    {
        var service = CreateService();
        var ram = await service.CreateAsync(Input("ذاكرة RAM", "RAM-8", "ذاكرة", minStock: 5), 5, _staffId);
        var ssd = await service.CreateAsync(Input("قرص SSD", "SSD-1", "تخزين", minStock: 2), 10, _staffId);

        Assert.Equal(2, (await service.ListAsync(null, false)).Count);
        Assert.Equal([ram], (await service.ListAsync("ram-8", false)).Select(p => p.Id));
        Assert.Equal([ssd], (await service.ListAsync("تخزين", false)).Select(p => p.Id));
        Assert.Empty(await service.ListAsync("%", false));
        var low = Assert.Single(await service.ListAsync(null, lowStockOnly: true));
        Assert.Equal(ram, low.Id);
        Assert.True(low.IsLowStock);
    }

    [PostgresFact]
    public async Task Overview_FiltersStockStatusesAndSearch_WhileKeepingCatalogTotals()
    {
        var service = CreateService();
        var outOfStock = await service.CreateAsync(Input(sku: "OUT", minStock: 0), 0, _staffId);
        var below = await service.CreateAsync(Input(sku: "BELOW", category: "ملحقات", purchase: 8.250m), 1, _staffId);
        var atMinimum = await service.CreateAsync(Input(sku: "AT", purchase: 2.125m), 2, _staffId);
        var available = await service.CreateAsync(Input(sku: "ABOVE", purchase: 10.500m), 3, _staffId);

        var all = await service.GetOverviewAsync(null, InventoryFilter.All);
        Assert.Equal(4, all.Items.Count);
        Assert.Equal(new InventorySummary(4, 44m, 2, 1), all.Summary);
        Assert.Equal(StockStatus.OutOfStock, all.Items.Single(p => p.Id == outOfStock).Status);
        Assert.Equal(StockStatus.Low, all.Items.Single(p => p.Id == below).Status);
        Assert.Equal(StockStatus.Low, all.Items.Single(p => p.Id == atMinimum).Status);
        Assert.Equal(StockStatus.Available, all.Items.Single(p => p.Id == available).Status);

        Assert.Equal(new[] { below, atMinimum }, (await service.GetOverviewAsync(null, InventoryFilter.Low)).Items.Select(p => p.Id));
        Assert.Equal(outOfStock, Assert.Single((await service.GetOverviewAsync(null, InventoryFilter.OutOfStock)).Items).Id);
        Assert.Equal(available, Assert.Single((await service.GetOverviewAsync(null, InventoryFilter.Available)).Items).Id);
        var category = await service.GetOverviewAsync("  ملحقات  ", InventoryFilter.Low);
        Assert.Equal(below, Assert.Single(category.Items).Id);
        Assert.Equal(all.Summary, category.Summary);
        Assert.Empty((await service.GetOverviewAsync("above", InventoryFilter.Low)).Items);
        Assert.Equal(available, Assert.Single((await service.GetOverviewAsync("above", InventoryFilter.Available)).Items).Id);
    }

    [PostgresFact]
    public async Task UpdateDetails_ChangesDataAndPrices_ButNotQuantity()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 5, _staffId);
        var version = (await service.GetAsync(id)).Version;

        await service.UpdateDetailsAsync(id, Input("جديد", "NEW-1", "ذاكرة", 7m, 9m, 4), version);

        var detail = await service.GetAsync(id);
        Assert.Equal("جديد", detail.Name);
        Assert.Equal("NEW-1", detail.Sku);
        Assert.Equal(9m, detail.SellingPrice);
        Assert.Equal(4, detail.MinStock);
        Assert.Equal(5, detail.Quantity);
        Assert.NotEqual(version, detail.Version);
        Assert.Single(await service.ListMovementsAsync(id));
    }

    [PostgresFact]
    public async Task UpdateDetails_WithAStaleVersion_IsRejectedWithAConflict()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 5, _staffId);
        var stale = (await service.GetAsync(id)).Version;
        await service.UpdateDetailsAsync(id, Input("الأول"), stale);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateDetailsAsync(id, Input("الثاني"), stale));

        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, ex.Code);
        Assert.Equal("الأول", (await service.GetAsync(id)).Name);
    }

    [PostgresFact]
    public async Task UpdateDetails_ToAnExistingSku_IsRejected()
    {
        var service = CreateService();
        await service.CreateAsync(Input(sku: "A-1"), 0, _staffId);
        var id = await service.CreateAsync(Input(sku: "B-1"), 0, _staffId);

        var version = (await service.GetAsync(id)).Version;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => service.UpdateDetailsAsync(id, Input(sku: "a-1"), version));

        Assert.Equal(BusinessRuleCode.SkuAlreadyExists, ex.Code);
    }

    [PostgresFact]
    public async Task UpdateDetails_OfAMissingPart_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().UpdateDetailsAsync(12345, Input(), 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    [PostgresFact]
    public async Task StockIn_AddsQuantity_AndRecordsAMovement()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 3, _staffId);

        await service.StockInAsync(id, 4, " شحنة ", _staffId);

        Assert.Equal(7, (await service.GetAsync(id)).Quantity);
        var newest = (await service.ListMovementsAsync(id)).First();
        Assert.Equal(StockMovementType.StockIn, newest.Type);
        Assert.Equal(4, newest.QuantityDelta);
        Assert.Equal("شحنة", newest.Reason);
        Assert.Equal((7, 7, 2), await StoredVersusMovementsAsync(id));
    }

    [PostgresFact]
    public async Task StockIn_RejectsAZeroQuantity_InArabic()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 3, _staffId);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.StockInAsync(id, 0, null, _staffId));

        Assert.Contains("الكمية", ex.Message);
        Assert.Equal((3, 3, 1), await StoredVersusMovementsAsync(id));
    }

    [PostgresFact]
    public async Task Adjust_AppliesTheDelta_WithAReason()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 10, _staffId);

        await service.AdjustAsync(id, -4, "جرد: تالف", _staffId);

        Assert.Equal(6, (await service.GetAsync(id)).Quantity);
        var newest = (await service.ListMovementsAsync(id)).First();
        Assert.Equal(StockMovementType.Adjustment, newest.Type);
        Assert.Equal(-4, newest.QuantityDelta);
        Assert.Equal("جرد: تالف", newest.Reason);
        Assert.Equal((6, 6, 2), await StoredVersusMovementsAsync(id));
    }

    [PostgresFact]
    public async Task Adjust_WithoutAReason_IsRejectedInArabic_AndChangesNothing()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 10, _staffId);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.AdjustAsync(id, -1, "  ", _staffId));

        Assert.Contains("السبب", ex.Message);
        Assert.Equal((10, 10, 1), await StoredVersusMovementsAsync(id));
    }

    [PostgresFact]
    public async Task Adjust_BelowZero_IsRejectedAsInsufficientStock()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 3, _staffId);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.AdjustAsync(id, -4, "x", _staffId));

        Assert.Equal(BusinessRuleCode.InsufficientStock, ex.Code);
        Assert.Equal((3, 3, 1), await StoredVersusMovementsAsync(id));
    }

    [PostgresFact]
    public async Task Adjust_ByZero_IsRejected()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 3, _staffId);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.AdjustAsync(id, 0, "x", _staffId));

        Assert.Equal(BusinessRuleCode.General, ex.Code);
    }

    [PostgresFact]
    public async Task StockMovements_OfAMissingPart_ReportNotFound()
    {
        var service = CreateService();

        Assert.Equal(BusinessRuleCode.NotFound,
            (await Assert.ThrowsAsync<BusinessRuleException>(() => service.StockInAsync(999, 1, null, _staffId))).Code);
        Assert.Equal(BusinessRuleCode.NotFound,
            (await Assert.ThrowsAsync<BusinessRuleException>(() => service.AdjustAsync(999, 1, "x", _staffId))).Code);
        Assert.Equal(BusinessRuleCode.NotFound,
            (await Assert.ThrowsAsync<BusinessRuleException>(() => service.ListMovementsAsync(999))).Code);
    }

    [PostgresFact]
    public async Task Movements_AreListedNewestFirst()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 1, _staffId);
        await service.StockInAsync(id, 2, "ثانية", _staffId);
        await service.AdjustAsync(id, -1, "ثالثة", _staffId);

        var reasons = (await service.ListMovementsAsync(id)).Select(m => m.Reason).ToList();

        Assert.Equal(["ثالثة", "ثانية", StockMovement.OpeningBalanceReason], reasons);
    }

    [PostgresFact]
    public async Task Delete_RemovesAPartWithoutMovements()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 0, _staffId);

        await service.DeleteAsync(id, (await service.GetAsync(id)).Version);

        Assert.Empty(await service.ListAsync(null, false));
    }

    [PostgresFact]
    public async Task Delete_IsRefused_ForAPartWithMovements()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 5, _staffId);

        var version = (await service.GetAsync(id)).Version;

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(id, version));

        Assert.Equal(BusinessRuleCode.SparePartHasMovements, ex.Code);
        Assert.Single(await service.ListAsync(null, false));
    }

    [PostgresFact]
    public async Task Delete_WithAStaleVersion_IsRejectedWithAConflict()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 0, _staffId);
        var stale = (await service.GetAsync(id)).Version;
        await service.UpdateDetailsAsync(id, Input("جديد"), stale);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(id, stale));

        Assert.Equal(BusinessRuleCode.ConcurrencyConflict, ex.Code);
    }

    [PostgresFact]
    public async Task Delete_OfAMissingPart_ReportsNotFound()
    {
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().DeleteAsync(12345, 1));

        Assert.Equal(BusinessRuleCode.NotFound, ex.Code);
    }

    // ---- Concurrency (ADR 0002): stored quantity must equal the movement sum, never negative ----

    /// <summary>Runs the actions together (released by a barrier) and returns how many succeeded; any non-business failure fails the test.</summary>
    private static async Task<int> RunTogetherAsync(IEnumerable<Func<Task>> actions)
    {
        var list = actions.ToList();
        using var gate = new ManualResetEventSlim(false);
        var tasks = list.Select(action => Task.Run(async () =>
        {
            gate.Wait();
            try
            {
                await action();
                return true;
            }
            catch (BusinessRuleException ex) when (ex.Code is BusinessRuleCode.ConcurrencyConflict or BusinessRuleCode.InsufficientStock)
            {
                return false;
            }
        })).ToList();
        gate.Set();
        return (await Task.WhenAll(tasks)).Count(ok => ok);
    }

    [PostgresFact]
    public async Task ConcurrentAdjustments_OfTheLastUnit_LetExactlyOneSucceed()
    {
        var service = CreateService();
        for (var i = 0; i < 25; i++)
        {
            var id = await service.CreateAsync(Input(sku: $"LAST-{i}"), 1, _staffId);

            var succeeded = await RunTogetherAsync(Enumerable.Range(0, 2)
                .Select<int, Func<Task>>(_ => () => service.AdjustAsync(id, -1, "سباق", _staffId)));

            Assert.Equal(1, succeeded);
            Assert.Equal((0, 0, 2), await StoredVersusMovementsAsync(id));
        }
    }

    [PostgresFact]
    public async Task ConcurrentMixedWrites_KeepStoredQuantityEqualToTheMovementSum()
    {
        var service = CreateService();
        var id = await service.CreateAsync(Input(), 4, _staffId);

        for (var round = 0; round < 15; round++)
        {
            var actions = new List<Func<Task>>();
            for (var i = 0; i < 3; i++)
            {
                actions.Add(() => service.StockInAsync(id, 2, null, _staffId));
                actions.Add(() => service.AdjustAsync(id, -3, "تالف", _staffId));
            }

            var succeeded = await RunTogetherAsync(actions);
            Assert.InRange(succeeded, 1, 6);

            var (quantity, sum, _) = await StoredVersusMovementsAsync(id);
            Assert.Equal(sum, quantity);
            Assert.True(quantity >= 0);
        }
    }
}
