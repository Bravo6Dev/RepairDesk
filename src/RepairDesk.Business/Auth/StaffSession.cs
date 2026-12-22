namespace RepairDesk.Business;

/// <summary>The authenticated staff member, returned by login.</summary>
public sealed record StaffSession
{
    internal StaffSession(int staffAccountId, string displayName)
    {
        StaffAccountId = staffAccountId;
        DisplayName = displayName;
    }

    public int StaffAccountId { get; }
    public string DisplayName { get; }
}
