namespace RepairDesk.DataAccess;

/// <summary>Database constraint/index names, so services can map violations to business errors.</summary>
public static class ConstraintNames
{
    public const string StaffAccountUsernameUnique = "ux_staff_accounts_username";
}
