namespace RepairDesk.DataAccess;

/// <summary>Database constraint/index names, so services can map violations to business errors.</summary>
public static class ConstraintNames
{
    public const string StaffAccountPhoneNumberUnique = "ux_staff_accounts_phone_number";
    public const string SparePartSkuUnique = "ux_spare_parts_sku";
    public const string SparePartQuantityNonNegative = "ck_spare_parts_quantity_non_negative";
    public const string SparePartPricesNonNegative = "ck_spare_parts_prices_non_negative";
    public const string SparePartMinStockNonNegative = "ck_spare_parts_min_stock_non_negative";
    public const string RepairOneActivePerDevice = "ux_repair_orders_active_device";
    public const string RepairCostsNonNegative = "ck_repair_orders_costs_non_negative";
    public const string RepairCancelledHasReason = "ck_repair_orders_cancelled_has_reason";
    public const string RepairLaborNonNegative = "ck_repair_orders_labor_non_negative";
    public const string RepairCompletedHasDate = "ck_repair_orders_completed_has_date";
    public const string RepairInvoicedState = "ck_repair_orders_invoiced_state";
    public const string RepairPartUnique = "ux_repair_parts_repair_part";
    public const string RepairPartQuantities = "ck_repair_parts_quantities";
    public const string RepairPartPricesNonNegative = "ck_repair_parts_prices_non_negative";
    public const string RepairApprovalAmountNonNegative = "ck_repair_approvals_amount_non_negative";
    public const string RepairDeliveredState = "ck_repair_orders_delivered_state";
    public const string InvoiceNumberUnique = "ux_invoices_invoice_number";
    public const string InvoiceOnePerRepair = "ux_invoices_repair_order_id";
    public const string InvoiceAmountsNonNegative = "ck_invoices_amounts_non_negative";
    public const string InvoiceDiscountWithinSubtotal = "ck_invoices_discount_within_subtotal";
    public const string InvoiceTotalConsistent = "ck_invoices_total_consistent";
    public const string InvoicePaidWithinTotal = "ck_invoices_paid_within_total";
    public const string InvoiceLineValues = "ck_invoice_lines_values";
    public const string PaymentAmountPositive = "ck_payments_amount_positive";
    public const string StockMovementDeltaNonZero = "ck_stock_movements_delta_non_zero";
}
