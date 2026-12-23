namespace RepairDesk.DataAccess.Entities;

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

public sealed class RepairRuleException(RepairRule rule, string message) : InvalidOperationException(message)
{
    public RepairRule Rule { get; } = rule;
}
