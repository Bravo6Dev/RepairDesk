using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Maps an entity rule refusal to the Arabic business error shown to the user; shared by repair and billing services.</summary>
internal static class RepairRuleMapping
{
    public static BusinessRuleException ToBusinessError(RepairRuleException ex) => ex.Rule switch
    {
        RepairRule.DiagnosisRequired => new(Messages.DiagnosisRequired, BusinessRuleCode.DiagnosisRequired),
        RepairRule.TechnicianRequired => new(Messages.TechnicianRequired, BusinessRuleCode.TechnicianRequired),
        RepairRule.InsufficientStock => new(Messages.InsufficientStock, BusinessRuleCode.InsufficientStock),
        RepairRule.PartNotUsed => new(Messages.PartNotUsed, BusinessRuleCode.PartNotUsed),
        RepairRule.ReturnExceedsConsumed => new(Messages.ReturnExceedsConsumed, BusinessRuleCode.ReturnExceedsConsumed),
        RepairRule.AlreadyInvoiced => new(Messages.RepairAlreadyInvoiced, BusinessRuleCode.RepairAlreadyInvoiced),
        RepairRule.DiscountExceedsSubtotal => new(Messages.DiscountExceedsSubtotal, BusinessRuleCode.DiscountExceedsSubtotal),
        RepairRule.ReapprovalRequired => new(Messages.ReapprovalRequired, BusinessRuleCode.ReapprovalRequired),
        RepairRule.PaymentExceedsOutstanding => new(Messages.PaymentExceedsOutstanding, BusinessRuleCode.PaymentExceedsOutstanding),
        RepairRule.InvoiceRequired => new(Messages.InvoiceRequired, BusinessRuleCode.InvoiceRequired),
        RepairRule.InvoiceNotPaid => new(Messages.InvoiceNotPaid, BusinessRuleCode.InvoiceNotPaid),
        RepairRule.InvalidTransition => new(Messages.InvalidRepairTransition, BusinessRuleCode.InvalidRepairTransition),
        _ => throw new InvalidOperationException($"Repair rule '{ex.Rule}' has no business error mapping.", ex),
    };
}
