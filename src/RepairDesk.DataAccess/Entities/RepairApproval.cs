namespace RepairDesk.DataAccess.Entities;

/// <summary>Staff's record that the customer accepted <see cref="Amount"/>. Approvals accumulate; the latest governs billing.</summary>
public class RepairApproval
{
    public const int MaxNoteLength = 500;

    private RepairApproval()
    {
    }

    public int Id { get; private set; }
    public int RepairOrderId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTime ApprovedAt { get; private set; }
    public string? Note { get; private set; }
    public int StaffAccountId { get; private set; }

    internal static RepairApproval Create(decimal amount, string? note, int staffAccountId, DateTime approvedAtUtc) =>
        new() { Amount = amount, Note = note, StaffAccountId = staffAccountId, ApprovedAt = approvedAtUtc };
}
