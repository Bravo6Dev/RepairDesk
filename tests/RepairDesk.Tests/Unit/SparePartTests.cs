using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Tests.Unit;

public class SparePartTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Later = Now.AddHours(2);

    private static SparePart NewPart(int opening = 0, int minStock = 2, decimal purchase = 10.5m, decimal selling = 15m) =>
        SparePart.Create("  SSD 512GB  ", " ssd-512 ", " تخزين ", purchase, selling, minStock, opening, staffAccountId: 7, Now);

    [Fact]
    public void Create_NormalizesFields_AndUppercasesSku()
    {
        var part = NewPart();

        Assert.Equal("SSD 512GB", part.Name);
        Assert.Equal("SSD-512", part.Sku);
        Assert.Equal("تخزين", part.Category);
        Assert.Equal(10.5m, part.PurchasePrice);
        Assert.Equal(15m, part.SellingPrice);
        Assert.Equal(2, part.MinStock);
        Assert.Equal(Now, part.UpdatedAt);
    }

    [Fact]
    public void Create_WithOpeningQuantity_RecordsOneStockInMovement()
    {
        var part = NewPart(opening: 12);

        Assert.Equal(12, part.Quantity);
        var movement = Assert.Single(part.Movements);
        Assert.Equal(StockMovementType.StockIn, movement.Type);
        Assert.Equal(12, movement.QuantityDelta);
        Assert.Equal(StockMovement.OpeningBalanceReason, movement.Reason);
        Assert.Equal(7, movement.StaffAccountId);
        Assert.Equal(Now, movement.CreatedAt);
    }

    [Fact]
    public void Create_WithZeroOpening_HasNoMovement()
    {
        var part = NewPart(opening: 0);

        Assert.Equal(0, part.Quantity);
        Assert.Empty(part.Movements);
    }

    [Theory]
    [InlineData("", "S", "c", "name")]
    [InlineData("n", "  ", "c", "sku")]
    [InlineData("n", "S", "", "category")]
    public void Create_RejectsMissingRequiredText(string name, string sku, string category, string parameter)
    {
        var ex = Assert.Throws<ArgumentException>(
            () => SparePart.Create(name, sku, category, 1m, 2m, 0, 0, 1, Now));

        Assert.Equal(parameter, ex.ParamName);
    }

    [Theory]
    [InlineData(-1, 2, 0, 0, "purchasePrice")]
    [InlineData(1, -0.001, 0, 0, "sellingPrice")]
    [InlineData(1.0005, 2, 0, 0, "purchasePrice")]
    [InlineData(1, 2.0001, 0, 0, "sellingPrice")]
    [InlineData(1, 2, -1, 0, "minStock")]
    [InlineData(1, 2, 0, -1, "openingQuantity")]
    [InlineData(1000000000, 2, 0, 0, "purchasePrice")]
    public void Create_RejectsInvalidNumbers(double purchase, double selling, int minStock, int opening, string parameter)
    {
        var ex = Assert.Throws<ArgumentException>(
            () => SparePart.Create("n", "S", "c", (decimal)purchase, (decimal)selling, minStock, opening, 1, Now));

        Assert.Equal(parameter, ex.ParamName);
    }

    [Fact]
    public void Create_AcceptsThreeDecimalPrices()
    {
        var part = SparePart.Create("n", "S", "c", 0.001m, 999999999.999m, 0, 0, 1, Now);

        Assert.Equal(0.001m, part.PurchasePrice);
        Assert.Equal(999999999.999m, part.SellingPrice);
    }

    [Fact]
    public void Create_RejectsNonUtcTimestamp()
    {
        Assert.Throws<ArgumentException>(
            () => SparePart.Create("n", "S", "c", 1m, 2m, 0, 0, 1, DateTime.SpecifyKind(Now, DateTimeKind.Unspecified)));
    }

    [Fact]
    public void UpdateDetails_ChangesDescriptiveAndPricingData_NotQuantity()
    {
        var part = NewPart(opening: 5);

        part.UpdateDetails("New", "x-1", "ذاكرة", 3m, 4m, 9, Later);

        Assert.Equal("New", part.Name);
        Assert.Equal("X-1", part.Sku);
        Assert.Equal("ذاكرة", part.Category);
        Assert.Equal(3m, part.PurchasePrice);
        Assert.Equal(4m, part.SellingPrice);
        Assert.Equal(9, part.MinStock);
        Assert.Equal(Later, part.UpdatedAt);
        Assert.Equal(5, part.Quantity);
        Assert.Single(part.Movements);
    }

    [Fact]
    public void UpdateDetails_WithInvalidValue_LeavesEntityUnchanged()
    {
        var part = NewPart();

        Assert.Throws<ArgumentException>(() => part.UpdateDetails("New", "x-1", "ذاكرة", 3m, -4m, 9, Later));

        Assert.Equal("SSD 512GB", part.Name);
        Assert.Equal("SSD-512", part.Sku);
        Assert.Equal(Now, part.UpdatedAt);
    }

    [Fact]
    public void StockIn_IncreasesQuantity_AndAppendsMovement()
    {
        var part = NewPart(opening: 3);

        part.StockIn(4, "  شحنة جديدة ", staffAccountId: 9, Later);

        Assert.Equal(7, part.Quantity);
        Assert.Equal(Later, part.UpdatedAt);
        var movement = part.Movements.Last();
        Assert.Equal(StockMovementType.StockIn, movement.Type);
        Assert.Equal(4, movement.QuantityDelta);
        Assert.Equal("شحنة جديدة", movement.Reason);
        Assert.Equal(9, movement.StaffAccountId);
        Assert.Equal(Later, movement.CreatedAt);
    }

    [Fact]
    public void StockIn_ReasonIsOptional()
    {
        var part = NewPart();

        part.StockIn(1, null, 1, Later);

        Assert.Null(part.Movements.Single().Reason);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void StockIn_RejectsNonPositiveQuantity(int quantity)
    {
        var part = NewPart(opening: 3);

        var ex = Assert.Throws<ArgumentException>(() => part.StockIn(quantity, null, 1, Later));

        Assert.Equal("quantity", ex.ParamName);
        Assert.Equal(3, part.Quantity);
    }

    [Fact]
    public void StockIn_RejectsQuantityBeyondTheMaximum()
    {
        var part = NewPart(opening: SparePart.MaxQuantity);

        var ex = Assert.Throws<ArgumentException>(() => part.StockIn(1, null, 1, Later));

        Assert.Equal("quantity", ex.ParamName);
        Assert.Equal(SparePart.MaxQuantity, part.Quantity);
    }

    [Fact]
    public void Adjust_AppliesSignedDelta_WithMandatoryReason()
    {
        var part = NewPart(opening: 10);

        part.Adjust(-4, " جرد: تالف ", 2, Later);
        part.Adjust(1, "جرد: زيادة", 2, Later);

        Assert.Equal(7, part.Quantity);
        var movements = part.Movements.ToList();
        Assert.Equal(StockMovementType.Adjustment, movements[1].Type);
        Assert.Equal(-4, movements[1].QuantityDelta);
        Assert.Equal("جرد: تالف", movements[1].Reason);
        Assert.Equal(1, movements[2].QuantityDelta);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Adjust_RequiresAReason(string? reason)
    {
        var part = NewPart(opening: 10);

        var ex = Assert.Throws<ArgumentException>(() => part.Adjust(-1, reason!, 2, Later));

        Assert.Equal("reason", ex.ParamName);
        Assert.Equal(10, part.Quantity);
        Assert.Single(part.Movements);
    }

    [Fact]
    public void Adjust_RejectsZeroDelta()
    {
        var part = NewPart(opening: 10);

        var ex = Assert.Throws<ArgumentException>(() => part.Adjust(0, "x", 2, Later));

        Assert.Equal("delta", ex.ParamName);
    }

    [Fact]
    public void Adjust_CannotTakeStockBelowZero()
    {
        var part = NewPart(opening: 3);

        var ex = Assert.Throws<ArgumentException>(() => part.Adjust(-4, "x", 2, Later));

        Assert.Equal("delta", ex.ParamName);
        Assert.Equal(3, part.Quantity);
        Assert.Single(part.Movements);
        Assert.Equal(Now, part.UpdatedAt);
    }

    [Fact]
    public void Adjust_CanTakeStockToExactlyZero()
    {
        var part = NewPart(opening: 3);

        part.Adjust(-3, "x", 2, Later);

        Assert.Equal(0, part.Quantity);
    }

    [Theory]
    [InlineData(5, 2, false)]
    [InlineData(3, 2, false)]
    [InlineData(2, 2, true)]
    [InlineData(0, 2, true)]
    [InlineData(0, 0, true)]
    public void IsLowStock_WhenQuantityIsAtOrBelowTheThreshold(int quantity, int minStock, bool expected)
    {
        var part = NewPart(opening: quantity, minStock: minStock);

        Assert.Equal(expected, part.IsLowStock);
    }

    [Fact]
    public void QuantityAlwaysEqualsTheMovementSum()
    {
        var part = NewPart(opening: 10);
        part.StockIn(5, null, 1, Later);
        part.Adjust(-6, "x", 1, Later);
        part.StockIn(2, null, 1, Later);

        Assert.Equal(part.Movements.Sum(m => m.QuantityDelta), part.Quantity);
    }
}
