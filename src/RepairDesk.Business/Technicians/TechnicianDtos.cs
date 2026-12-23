namespace RepairDesk.Business;

public sealed record TechnicianInput(string FullName, string Phone, string Specialization);

public sealed record TechnicianListItem(
    int Id, string FullName, string Phone, string Specialization,
    int AssignedCount, int ActiveCount, int CompletedThisMonth, uint Version);

public sealed record TechnicianWorkload(
    int TechnicianCount, int ActiveCount, int CompletedThisMonth, IReadOnlyList<TechnicianListItem> Items);

public sealed record TechnicianDetail(int Id, string FullName, string Phone, string Specialization, int AssignedCount, uint Version);

public sealed record TechnicianCompletionWeek(DateOnly Start, DateOnly End, int Count);

public sealed record TechnicianOverview(
    TechnicianDetail Technician, int ActiveCount, int CompletedThisMonth, int AwaitingApprovalCount,
    IReadOnlyList<TechnicianCompletionWeek> Weeks, IReadOnlyList<RepairListItem> Orders);
