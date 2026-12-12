namespace RepairDesk.DataAccess.Entities;

/// <summary>
/// A catalogued part. <see cref="Quantity"/> is stored and changes only through methods that also append the
/// matching <see cref="StockMovement"/> (ADR 0002); it is guarded by xmin and a CHECK (quantity &gt;= 0).
/// </summary>
public class SparePart
{
    public const int MaxNameLength = 150;
    public const int MaxSkuLength = 50;
    public const int MaxCategoryLength = 80;
    public const int MaxQuantity = 1_000_000;

    private readonly List<StockMovement> _movements = [];

    private SparePart()
    {
        Name = string.Empty;
        Sku = string.Empty;
        Category = string.Empty;
    }

    public int Id { get; private set; }
    public string Name { get; private set; }
    public string Sku { get; private set; }
    public string Category { get; private set; }
    public decimal PurchasePrice { get; private set; }
    public decimal SellingPrice { get; private set; }
    public int Quantity { get; private set; }
    public int MinStock { get; private set; }

    /// <summary>Touched by every change so an UPDATE (and a new xmin) is always issued.</summary>
    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<StockMovement> Movements => _movements.AsReadOnly();

    public bool IsLowStock => Quantity <= MinStock;

    /// <summary>SKUs are trimmed and upper-cased so they are unique case-insensitively.</summary>
    public static string NormalizeSku(string? sku) => (sku ?? string.Empty).Trim().ToUpperInvariant();

    /// <summary>Creates the part; a positive <paramref name="openingQuantity"/> is recorded as a Stock In movement.</summary>
    public static SparePart Create(
        string name, string sku, string category, decimal purchasePrice, decimal sellingPrice,
        int minStock, int openingQuantity, int staffAccountId, DateTime createdAtUtc)
    {
        RequireUtc(createdAtUtc, nameof(createdAtUtc));
        if (openingQuantity < 0 || openingQuantity > MaxQuantity)
        {
            throw new ArgumentException($"Must be 0-{MaxQuantity}.", nameof(openingQuantity));
        }

        var part = new SparePart();
        part.UpdateDetails(name, sku, category, purchasePrice, sellingPrice, minStock, createdAtUtc);
        if (openingQuantity > 0)
        {
            part.Apply(StockMovementType.StockIn, openingQuantity, StockMovement.OpeningBalanceReason, staffAccountId, createdAtUtc);
        }

        return part;
    }

    /// <summary>Descriptive and pricing data only; quantity is never edited here. Validates first, so a failure changes nothing.</summary>
    public void UpdateDetails(
        string name, string sku, string category, decimal purchasePrice, decimal sellingPrice, int minStock, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validName = Field.Required(name, MaxNameLength, nameof(name));
        var validSku = Field.Required(NormalizeSku(sku), MaxSkuLength, nameof(sku));
        var validCategory = Field.Required(category, MaxCategoryLength, nameof(category));
        var validPurchase = Field.Money(purchasePrice, nameof(purchasePrice));
        var validSelling = Field.Money(sellingPrice, nameof(sellingPrice));
        if (minStock < 0 || minStock > MaxQuantity)
        {
            throw new ArgumentException($"Must be 0-{MaxQuantity}.", nameof(minStock));
        }

        Name = validName;
        Sku = validSku;
        Category = validCategory;
        PurchasePrice = validPurchase;
        SellingPrice = validSelling;
        MinStock = minStock;
        UpdatedAt = atUtc;
    }

    public void StockIn(int quantity, string? reason, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        if (quantity <= 0 || (long)Quantity + quantity > MaxQuantity)
        {
            throw new ArgumentException($"Must be positive and keep stock at most {MaxQuantity}.", nameof(quantity));
        }

        var validReason = Field.Optional(reason, StockMovement.MaxReasonLength, nameof(reason));
        Apply(StockMovementType.StockIn, quantity, validReason, staffAccountId, atUtc);
    }

    /// <summary>A signed correction (stocktake, damage) with a mandatory reason; stock cannot go below zero.</summary>
    public void Adjust(int delta, string reason, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        var validReason = Field.Required(reason, StockMovement.MaxReasonLength, nameof(reason));
        if (delta == 0 || (long)Quantity + delta < 0 || (long)Quantity + delta > MaxQuantity)
        {
            throw new ArgumentException(
                $"Must be non-zero and keep stock between 0 and {MaxQuantity}.", nameof(delta));
        }

        Apply(StockMovementType.Adjustment, delta, validReason, staffAccountId, atUtc);
    }

    /// <summary>Takes stock for a repair. Only <see cref="RepairOrder"/> calls this, so stock and usage change together.</summary>
    internal void Consume(int quantity, int repairOrderId, RepairPart usage, int staffAccountId, DateTime atUtc)
    {
        if (quantity > Quantity)
        {
            throw new RepairRuleException(RepairRule.InsufficientStock, "Not enough stock.");
        }

        Apply(StockMovementType.RepairConsumption, -quantity, null, staffAccountId, atUtc, repairOrderId, usage);
    }

    /// <summary>Puts unused quantity back into stock for a repair. Only <see cref="RepairOrder"/> calls this.</summary>
    internal void Return(int quantity, int repairOrderId, RepairPart usage, int staffAccountId, DateTime atUtc) =>
        Apply(StockMovementType.Return, quantity, null, staffAccountId, atUtc, repairOrderId, usage);

    private void Apply(
        StockMovementType type, int delta, string? reason, int staffAccountId, DateTime atUtc,
        int? repairOrderId = null, RepairPart? usage = null)
    {
        Quantity += delta;
        UpdatedAt = atUtc;
        _movements.Add(StockMovement.Create(type, delta, reason, staffAccountId, atUtc, repairOrderId, usage));
    }

    private static void RequireUtc(DateTime value, string parameter)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", parameter);
        }
    }
}
