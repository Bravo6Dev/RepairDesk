namespace RepairDesk.Business;

/// <summary>The authenticated staff member, returned by login.</summary>
public sealed record StaffSession(int StaffAccountId, string DisplayName);
