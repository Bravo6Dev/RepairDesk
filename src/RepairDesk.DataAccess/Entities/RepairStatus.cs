namespace RepairDesk.DataAccess.Entities;

public enum RepairStatus
{
    Received,
    Diagnosing,
    AwaitingApproval,
    InProgress,
    Completed,
    Delivered,
    Cancelled,
}
