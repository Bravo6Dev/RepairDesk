using RepairDesk.Business;
using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Presentation.Controls;

internal enum RepairStepState { Muted, Done, Current, Cancelled }

internal static class RepairProgress
{
    public static RepairStepState[] States(RepairStatus status, IReadOnlyList<RepairHistoryItem> history)
    {
        var states = new RepairStepState[(int)RepairStatus.Delivered + 1];
        var stage = status == RepairStatus.Cancelled
            ? history.LastOrDefault(h => h.ToStatus == RepairStatus.Cancelled)?.FromStatus
            : status;
        for (var i = 0; i < states.Length; i++)
        {
            if (status == RepairStatus.Delivered || i < (int?)stage)
                states[i] = RepairStepState.Done;
            else if (i == (int?)stage)
                states[i] = status == RepairStatus.Cancelled ? RepairStepState.Cancelled : RepairStepState.Current;
        }
        return states;
    }
}
