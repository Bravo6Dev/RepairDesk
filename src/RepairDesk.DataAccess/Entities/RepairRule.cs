namespace RepairDesk.DataAccess.Entities;

/// <summary>The lifecycle rule a <see cref="RepairRuleException"/> reports, so callers can show a specific Arabic message.</summary>
public enum RepairRule
{
    InvalidTransition,
    DiagnosisRequired,
    TechnicianRequired,
    InsufficientStock,
    PartNotUsed,
    ReturnExceedsConsumed,
    AlreadyInvoiced,
    DiscountExceedsSubtotal,
    ReapprovalRequired,
    PaymentExceedsOutstanding,
    InvoiceRequired,
    InvoiceNotPaid,
}

/// <summary>A repair operation refused by the lifecycle rules (not by invalid input, which is an <see cref="ArgumentException"/>).</summary>
public sealed class RepairRuleException(RepairRule rule, string message) : InvalidOperationException(message)
{
    public RepairRule Rule { get; } = rule;
}
