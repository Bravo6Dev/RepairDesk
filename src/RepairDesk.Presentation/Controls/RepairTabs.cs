using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Presentation.Controls;

internal enum RepairTab { Diagnosis, Parts, Billing, History }

internal static class RepairTabs
{
    public static RepairTab ForStatus(RepairStatus status) => status switch
    {
        RepairStatus.InProgress => RepairTab.Parts,
        RepairStatus.Completed or RepairStatus.Delivered => RepairTab.Billing,
        RepairStatus.Cancelled => RepairTab.History,
        _ => RepairTab.Diagnosis,
    };
}
