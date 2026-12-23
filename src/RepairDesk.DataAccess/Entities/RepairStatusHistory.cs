namespace RepairDesk.DataAccess.Entities;

public class RepairStatusHistory
{
    public const int MaxNoteLength = 500;

    private RepairStatusHistory()
    {
    }

    public int Id { get; private set; }
    public int RepairOrderId { get; private set; }

    public RepairStatus? FromStatus { get; private set; }
    public RepairStatus ToStatus { get; private set; }
    public DateTime ChangedAt { get; private set; }
    public string? Note { get; private set; }
    public int StaffAccountId { get; private set; }

    internal static RepairStatusHistory Create(
        RepairStatus? from, RepairStatus to, string? note, int staffAccountId, DateTime changedAtUtc) =>
        new() { FromStatus = from, ToStatus = to, Note = note, StaffAccountId = staffAccountId, ChangedAt = changedAtUtc };
}
