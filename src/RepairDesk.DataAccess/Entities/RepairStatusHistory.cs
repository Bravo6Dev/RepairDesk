namespace RepairDesk.DataAccess.Entities;

/// <summary>An immutable audit row of one status change. Only <see cref="RepairOrder"/> creates them.</summary>
public class RepairStatusHistory
{
    public const int MaxNoteLength = 500;

    private RepairStatusHistory()
    {
    }

    public int Id { get; private set; }
    public int RepairOrderId { get; private set; }

    /// <summary>Null for the first entry (reception).</summary>
    public RepairStatus? FromStatus { get; private set; }
    public RepairStatus ToStatus { get; private set; }
    public DateTime ChangedAt { get; private set; }
    public string? Note { get; private set; }
    public int StaffAccountId { get; private set; }

    internal static RepairStatusHistory Create(
        RepairStatus? from, RepairStatus to, string? note, int staffAccountId, DateTime changedAtUtc) =>
        new() { FromStatus = from, ToStatus = to, Note = note, StaffAccountId = staffAccountId, ChangedAt = changedAtUtc };
}
