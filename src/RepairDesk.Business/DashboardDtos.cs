using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

public sealed record StatusCount(RepairStatus Status, int Count);

/// <summary>Cash collected (payments, not invoices issued) in one Africa/Tripoli calendar month.</summary>
public sealed record MonthlyRevenue(int Year, int Month, decimal Revenue);

/// <summary>
/// The dashboard figures. <see cref="ActiveRepairs"/> is every repair not yet Delivered or Cancelled. "This month" is the current
/// Africa/Tripoli month: <see cref="CompletedThisMonth"/> counts completion instants in it (a repair delivered later still counts,
/// and a reopened one counts only once completed again). <see cref="MonthlyTrend"/> is the last twelve months, oldest first.
/// </summary>
public sealed record DashboardSnapshot(
    int ActiveRepairs, int CompletedThisMonth, decimal CollectedRevenueThisMonth, int LowStockCount,
    IReadOnlyList<StatusCount> StatusDistribution, IReadOnlyList<MonthlyRevenue> MonthlyTrend);
