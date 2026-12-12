namespace RepairDesk.DataAccess;

/// <summary>Database constraint/index names, so services can map violations to business errors.</summary>
public static class ConstraintNames
{
    public const string StaffAccountUsernameUnique = "ux_staff_accounts_username";
    public const string SparePartSkuUnique = "ux_spare_parts_sku";
    public const string SparePartQuantityNonNegative = "ck_spare_parts_quantity_non_negative";
    public const string SparePartPricesNonNegative = "ck_spare_parts_prices_non_negative";
    public const string SparePartMinStockNonNegative = "ck_spare_parts_min_stock_non_negative";
    public const string StockMovementDeltaNonZero = "ck_stock_movements_delta_non_zero";
}
