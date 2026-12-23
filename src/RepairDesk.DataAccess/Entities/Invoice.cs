namespace RepairDesk.DataAccess.Entities;

public class Invoice
{
    private readonly List<InvoiceLine> _lines = [];
    private readonly List<Payment> _payments = [];

    private Invoice()
    {
        RepairOrder = null!;
    }

    public int Id { get; private set; }

    public string InvoiceNumber { get; private set; } = null!;

    public int RepairOrderId { get; private set; }
    public RepairOrder RepairOrder { get; private set; }
    public decimal LaborAmount { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Total { get; private set; }
    public decimal PaidAmount { get; private set; }
    public DateTime IssuedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyCollection<InvoiceLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    public decimal Outstanding => Total - PaidAmount;

    public InvoicePaymentStatus PaymentStatus =>
        Outstanding == 0 ? InvoicePaymentStatus.Paid
        : PaidAmount == 0 ? InvoicePaymentStatus.Unpaid
        : InvoicePaymentStatus.PartiallyPaid;

    public static Invoice Create(RepairOrder repair, decimal discount, DateTime atUtc)
    {
        ArgumentNullException.ThrowIfNull(repair);
        RequireUtc(atUtc, nameof(atUtc));
        var validDiscount = Field.Money(discount, nameof(discount));
        repair.RequireInvoiceable();

        var subtotal = repair.ActualCostBeforeDiscount;
        if (validDiscount > subtotal)
        {
            throw new RepairRuleException(RepairRule.DiscountExceedsSubtotal, "The discount cannot exceed the subtotal.");
        }

        var total = subtotal - validDiscount;
        if (repair.LatestApprovedAmount is not { } approved || total > approved)
        {
            throw new RepairRuleException(RepairRule.ReapprovalRequired, "The actual cost exceeds the latest approved amount.");
        }

        var invoice = new Invoice
        {
            RepairOrder = repair,
            LaborAmount = repair.LaborCost,
            Subtotal = subtotal,
            Discount = validDiscount,
            Total = total,
            IssuedAt = atUtc,
            UpdatedAt = atUtc,
        };
        invoice._lines.AddRange(repair.Parts.Where(p => p.NetQuantity > 0).Select(InvoiceLine.From));
        repair.MarkInvoiced(atUtc);
        return invoice;
    }

    public void RecordPayment(decimal amount, int staffAccountId, DateTime atUtc)
    {
        RequireUtc(atUtc, nameof(atUtc));
        if (amount <= 0)
        {
            throw new ArgumentException("Must be positive.", nameof(amount));
        }

        var valid = Field.Money(amount, nameof(amount));
        if (valid > Outstanding)
        {
            throw new RepairRuleException(RepairRule.PaymentExceedsOutstanding, "The payment exceeds the outstanding balance.");
        }

        _payments.Add(Payment.Create(valid, staffAccountId, atUtc));
        PaidAmount += valid;
        UpdatedAt = atUtc;
    }

    internal void Touch(DateTime atUtc) => UpdatedAt = atUtc;

    private static void RequireUtc(DateTime value, string parameter)
    {
        if (value.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", parameter);
        }
    }
}
