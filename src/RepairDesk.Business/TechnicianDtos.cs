namespace RepairDesk.Business;

public sealed record TechnicianInput(string FullName, string Phone, string Specialization);

/// <summary>
/// Workload of one technician over all time: <see cref="AssignedCount"/> repairs ever assigned, <see cref="ActiveCount"/> still being worked on
/// (not completed, delivered or cancelled), <see cref="CompletedCount"/> with a completion time and <see cref="AverageDuration"/> from reception
/// to completion over those (null when none). <see cref="Version"/> is the concurrency token.
/// </summary>
public sealed record TechnicianListItem(
    int Id, string FullName, string Phone, string Specialization,
    int AssignedCount, int ActiveCount, int CompletedCount, TimeSpan? AverageDuration, uint Version);

/// <summary><see cref="Version"/> is the row's concurrency token; send it back with the edit or delete.</summary>
public sealed record TechnicianDetail(int Id, string FullName, string Phone, string Specialization, int AssignedCount, uint Version);
