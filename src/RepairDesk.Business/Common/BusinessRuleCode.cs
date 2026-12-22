namespace RepairDesk.Business;

/// <summary>Machine-readable reason of a <see cref="BusinessRuleException"/>, for callers that must react to it.</summary>
public enum BusinessRuleCode
{
    General = 0,
    AccountAlreadyExists,
    NotFound,
    ConcurrencyConflict,
    CustomerHasDevices,
    DeviceHasRepairs,
    TechnicianHasRepairs,
    SkuAlreadyExists,
    SparePartHasMovements,
    InsufficientStock,
    DeviceHasActiveRepair,
    InvalidRepairTransition,
    DiagnosisRequired,
    TechnicianRequired,
    PartNotUsed,
    ReturnExceedsConsumed,
    RepairAlreadyInvoiced,
    DiscountExceedsSubtotal,
    ReapprovalRequired,
    PaymentExceedsOutstanding,
    InvoiceRequired,
    InvoiceNotPaid,
    NoStaffAccount,
    DemoDataAlreadyExists,
    InvalidPhoneNumber,
    PhoneNumberTaken,
    IncorrectCurrentPassword,
}
